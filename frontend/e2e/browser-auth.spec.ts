import { expect, test, type BrowserContext, type Page } from '@playwright/test';

const origin = 'http://127.0.0.1:4317';
const email = 'synthetic@example.test';
const password = 'Synthetic-current-01!';
const sid = '11111111-1111-4111-8111-111111111111';
const userId = '22222222-2222-4222-8222-222222222222';

type Mode = 'denied' | 'forced' | 'standard';
async function fixture(context: BrowserContext, mode: Mode) {
  let loginCalls = 0;
  let refreshCalls = 0;
  let logoutCalls = 0;
  let passwordCalls = 0;
  let loginHandle: string | undefined;
  let revoked = false;
  const unexpected: string[] = [];
  const tokens = () => ({
    userId, email, roles: ['Operador'], organizationId: null, organizationName: null,
    contextId: null, cuentaPersonal: false, cambioContrasenaPendiente: mode === 'forced',
    // An unsigned synthetic payload is only parsed by the UI; never sent to an actual API.
    accessToken: `e30.${Buffer.from(JSON.stringify({ sid })).toString('base64url')}.test`,
    accessTokenExpiresAtUtc: new Date(Date.now() + 15 * 60_000).toISOString(),
  });
  await context.route('**/*', async (route) => {
    const request = route.request();
    const url = new URL(request.url());
    if (url.origin !== origin) { await route.abort(); return; }
    if (!/^\/(auth|clientes|cobros)-api(?:\/|$)/.test(url.pathname)) {
      await route.continue(); return;
    }
    const path = url.pathname.replace(/^\/auth-api/, '');
    const method = request.method();
    if (path === '/api/auth/login' && method === 'POST') {
      loginCalls++;
      const body = request.postDataJSON() as { email: string; password: string; codigoMfa: string | null };
      expect(body.email).toBe(email);
      expect(body.password).toBe(password);
      loginHandle = request.headers()['x-orqelith-session'];
      expect(loginHandle).toMatch(/^[a-f0-9]{32}$/);
      if (mode === 'denied') { await route.fulfill({ status: 401, json: { detail: 'Credenciales inválidas.' } }); return; }
      if (mode === 'forced' && !body.codigoMfa) { await route.fulfill({ status: 401, json: { code: 'MFA_REQUIRED' } }); return; }
      if (mode === 'forced') expect(body.codigoMfa).toBe('123456');
      await route.fulfill({ json: { success: true, message: '', data: tokens() } }); return;
    }
    if (path === '/api/auth/refresh' && method === 'POST') {
      refreshCalls++;
      expect(request.headers()['x-orqelith-session']).toBe(loginHandle);
      expect(request.headers()['x-orqelith-refresh-attempt']).toMatch(/^[a-f0-9]{32}$/);
      if (revoked) { await route.fulfill({ status: 401, json: { detail: 'Sesión vencida.' } }); return; }
      await route.fulfill({ json: { success: true, message: '', data: tokens() } }); return;
    }
    if (path === '/api/auth/password/change' && method === 'POST') {
      passwordCalls++;
      expect(request.postDataJSON()).toEqual({ contrasenaActual: password, nuevaContrasena: 'Synthetic-new-02!', confirmarContrasena: 'Synthetic-new-02!' });
      revoked = true; await route.fulfill({ status: 204 }); return;
    }
    if (path === '/api/auth/logout' && method === 'POST') {
      logoutCalls++; revoked = true; await route.fulfill({ status: 204 }); return;
    }
    if (path === '/api/auth/session/validate' || path === '/api/auth/session/activity') {
      await route.fulfill({ status: revoked ? 401 : 204 }); return;
    }
    if (path === '/api/organizaciones/mias' && method === 'POST') {
      await route.fulfill({ json: { pagina: 1, tamanoPagina: 20, totalRegistros: 0, totalPaginas: 0, registros: [] } }); return;
    }
    unexpected.push(`${method} ${url.pathname}`);
    await route.fulfill({ status: 500, json: { detail: 'Unexpected synthetic API call' } });
  });
  return { counts: () => ({ loginCalls, refreshCalls, logoutCalls, passwordCalls }), unexpected };
}

async function credentials(page: Page) {
  await page.goto('/auth/login');
  await page.locator('input[formcontrolname="email"]').fill(email);
  await page.locator('input[formcontrolname="password"]').fill(password);
  await page.getByRole('button', { name: 'Iniciar sesión' }).click();
}

test('protected route redirects and invalid login associates errors with fields', async ({ context, page }) => {
  const api = await fixture(context, 'denied');
  await page.goto('/usuarios');
  await expect(page).toHaveURL(/\/auth\/login$/);
  await page.getByRole('button', { name: 'Iniciar sesión' }).click();
  const field = page.locator('input[formcontrolname="email"]');
  await expect(field).toHaveAttribute('aria-invalid', 'true');
  await expect(field).toHaveAttribute('aria-describedby', 'orq-login-email-error');
  await expect(page.locator('#orq-login-email-error')).toBeVisible();
  expect(api.counts().loginCalls).toBe(0);
  expect(api.unexpected).toEqual([]);
});

test('credential rejection leaves the login usable without disclosing MFA', async ({ context, page }) => {
  const api = await fixture(context, 'denied');
  await credentials(page);
  await expect(page.locator('.form-error')).toHaveText('Credenciales inválidas.');
  await expect(page.locator('input[formcontrolname="codigoMfa"]')).toHaveCount(0);
  await expect(page.getByRole('button', { name: 'Iniciar sesión' })).toBeEnabled();
  expect(api.counts().loginCalls).toBe(1);
  expect(api.unexpected).toEqual([]);
});

test('MFA challenge and forced password change return to login', async ({ context, page }) => {
  const api = await fixture(context, 'forced');
  await credentials(page);
  await page.locator('input[formcontrolname="codigoMfa"]').fill('123456');
  await page.getByRole('button', { name: 'Verificar código' }).click();
  await expect(page).toHaveURL(/\/auth\/cambiar-contrasena-inicial$/);
  await page.locator('input[name="current"]').fill(password);
  const fields = page.locator('app-password-pair input[autocomplete="new-password"]');
  await fields.nth(0).fill('Synthetic-new-02!');
  await fields.nth(1).fill('Synthetic-new-02!');
  await page.getByRole('button', { name: 'Actualizar contraseña' }).click();
  await expect(page).toHaveURL(/\/auth\/login$/);
  expect(api.counts().loginCalls).toBe(2);
  expect(api.counts().passwordCalls).toBe(1);
  expect(api.unexpected).toEqual([]);
});

test('second tab restores the same session and the mobile menu returns keyboard focus', async ({ context, page }) => {
  const api = await fixture(context, 'standard');
  await credentials(page);
  await expect(page.getByRole('heading', { name: 'Selecciona una organización' })).toBeVisible();
  const second = await context.newPage();
  await second.setViewportSize({ width: 390, height: 844 });
  await second.goto('/organizaciones');
  await expect(second.getByRole('heading', { name: 'Selecciona una organización' })).toBeVisible();
  expect(api.counts().refreshCalls).toBe(1);
  const openMenu = second.getByRole('button', { name: 'Abrir menú' });
  await openMenu.click();
  await expect(second.getByRole('button', { name: 'Cerrar menú' })).toHaveAttribute('aria-expanded', 'true');
  await expect(second.locator('aside a.brand')).toBeFocused();
  await second.keyboard.press('Escape');
  await expect(openMenu).toBeFocused();
  await expect(openMenu).toHaveAttribute('aria-expanded', 'false');
  const skip = second.getByRole('link', { name: 'Saltar al contenido' });
  await skip.focus(); await skip.press('Enter');
  await expect(second.locator('#orq-main-content')).toBeFocused();
  expect(api.unexpected).toEqual([]);
});

test('forced-session logout clears the session and rejects protected navigation', async ({ context, page }) => {
  const api = await fixture(context, 'forced');
  await credentials(page);
  await page.locator('input[formcontrolname="codigoMfa"]').fill('123456');
  await page.getByRole('button', { name: 'Verificar código' }).click();
  await expect(page).toHaveURL(/\/auth\/cambiar-contrasena-inicial$/);
  await page.getByRole('button', { name: 'Cerrar sesión' }).click();
  await expect(page).toHaveURL(/\/auth\/login$/);
  await page.goto('/usuarios');
  await expect(page).toHaveURL(/\/auth\/login$/);
  expect(api.counts().logoutCalls).toBe(1);
  expect(api.unexpected).toEqual([]);
});
