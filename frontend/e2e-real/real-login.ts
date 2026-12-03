import { expect } from '@playwright/test';
import type { BrowserContext, Page } from '@playwright/test';

export const origin = 'http://127.0.0.1:4318';

/** Only isolated synthetic accounts; no external navigation or intercepted responses. */
export async function realLogin(context: BrowserContext, page: Page, prefix: string): Promise<{ accessToken: string; organizationId: string | null; contextId: string | null }> {
  const email = process.env[`${prefix}_EMAIL`];
  const password = process.env[`${prefix}_PASSWORD`];
  if (!email || !email.endsWith('@example.test') || !password) {
    throw new Error('Provide a dedicated synthetic account via process environment.');
  }
  // No fulfillment/mocked responses. The isolated same-origin reverse proxy must be running.
  await context.route('**/*', async (route) => {
    if (new URL(route.request().url()).origin !== origin) { await route.abort(); return; }
    await route.continue();
  });
  await page.goto('/usuarios');
  await expect(page).toHaveURL(/\/auth\/login$/);
  await page.locator('input[formcontrolname="email"]').fill(email);
  await page.locator('input[formcontrolname="password"]').fill(password);
  const loginResponse = page.waitForResponse((response) =>
    response.url() === `${origin}/auth-api/api/auth/login` && response.request().method() === 'POST');
  await page.getByRole('button', { name: 'Iniciar sesión' }).click();
  const login = await loginResponse;
  let issued = login;
  // Use only a dedicated account without enrollment or password-change pending. If MFA is enrolled, supply a fresh OTP locally.
  if (login.status() === 401 && (await login.json()).code === 'MFA_REQUIRED') {
    const field = page.locator('input[formcontrolname="codigoMfa"]');
    await expect(field).toBeVisible();
    const code = process.env[`${prefix}_RECOVERY`] ?? process.env[`${prefix}_OTP`];
    if (!code || !/^(?:\d{6}|[a-fA-F0-9]{32})$/.test(code)) throw new Error('Fresh synthetic MFA factor required in local process environment');
    await field.fill(code);
    const mfaResponse = page.waitForResponse((response) =>
      response.url() === `${origin}/auth-api/api/auth/login` && response.request().method() === 'POST');
    await page.getByRole('button', { name: 'Verificar código' }).click();
    issued = await mfaResponse;
    expect(issued.ok()).toBe(true);
  } else { expect(login.ok()).toBe(true); }
  await expect(page.getByRole('button', { name: 'Menú de usuario' })).toBeVisible();
  await expect(page).not.toHaveURL(/\/auth\//);
  const data = (await issued.json()).data;
  expect(typeof data?.accessToken).toBe('string');
  expect(!data?.refreshToken).toBe(true);
  return { accessToken: data.accessToken, organizationId: data.organizationId ?? null, contextId: data.contextId ?? null };
}
