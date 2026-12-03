import { expect, test, type APIRequestContext } from '@playwright/test';
import { origin, realLogin } from './real-login';

const required = (name: string): string => {
  const value = process.env[name];
  if (!value || !/^[0-9a-f-]{36}$/i.test(value)) throw new Error(`Missing synthetic identifier ${name}`);
  return value;
};

async function listIds(request: APIRequestContext, route: string, token: string): Promise<string[]> {
  const response = await request.post(`${origin}${route}`, {
    headers: { Authorization: `Bearer ${token}` }, data: { pagina: 1, tamanoPagina: 20 },
  });
  expect(response.status()).toBe(200);
  const payload = (await response.json()).data;
  expect(payload.totalRegistros).toBe(payload.registros.length);
  return payload.registros.map((row: { id: string }) => row.id.toLowerCase());
}

test('real multi-company login requires a selection and both APIs isolate tenant data', async ({ context, page }) => {
  const login = await realLogin(context, page, 'TRAMAVIREL_E2E_MULTI');
  expect(login.organizationId).toBeNull();
  await expect(page.getByRole('heading', { name: 'Selecciona una organización' })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Ingresar a E2E Empresa A' })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Ingresar a E2E Empresa B' })).toBeVisible();
  await expect(page.getByText('E2E Empresa sin acceso', { exact: true })).toHaveCount(0);
  for (const route of ['/clientes-api/api/personas/listar', '/cobros-api/api/cobros/listar']) {
    const denied = await page.request.post(`${origin}${route}`, {
      headers: { Authorization: `Bearer ${login.accessToken}` }, data: {},
    });
    expect(denied.status()).toBe(403);
  }
  const org = required('TRAMAVIREL_E2E_ORG_A');
  const contextResponse = page.waitForResponse(r => r.url() === `${origin}/auth-api/api/auth/contexto/${org}` && r.request().method() === 'POST');
  await page.getByRole('button', { name: 'Ingresar a E2E Empresa A' }).click();
  const selected = await contextResponse;
  expect(selected.status()).toBe(200);
  const tokens = (await selected.json()).data;
  expect(tokens.organizationId.toLowerCase()).toBe(org.toLowerCase());
  expect(!tokens.refreshToken).toBe(true);
  await expect(page.getByRole('heading', { name: 'Panel principal' })).toBeVisible();
  const cookies = (await context.cookies()).filter(c => c.name.startsWith('OrqelithRefresh'));
  expect(cookies.length).toBe(2);
  expect(cookies.every(c => c.httpOnly && c.sameSite === 'Strict')).toBe(true);
  expect(await listIds(page.request, '/clientes-api/api/personas/listar', tokens.accessToken)).toEqual([required('TRAMAVIREL_E2E_PERSON_A').toLowerCase()]);
  expect(await listIds(page.request, '/cobros-api/api/cobros/listar', tokens.accessToken)).toEqual([required('TRAMAVIREL_E2E_CHARGE_A').toLowerCase()]);
  await page.goto(`/organizaciones/${required('TRAMAVIREL_E2E_ORG_B')}/usuarios`);
  await expect(page).toHaveURL(/\/403$/);
  await page.goto('/sesiones');
  await page.getByRole('button', { name: 'Cerrar esta sesión' }).click();
  const revoke = page.waitForResponse(r => r.request().method() === 'DELETE' && r.url().includes('/api/auth/sessions/'));
  await page.getByRole('dialog').getByRole('button', { name: 'Cerrar sesión' }).click();
  expect((await revoke).status()).toBe(204);
  await expect(page).toHaveURL(/\/auth\/login$/);
  for (const route of ['/clientes-api/api/personas/listar', '/cobros-api/api/cobros/listar']) {
    const denied = await page.request.post(`${origin}${route}`, {
      headers: { Authorization: `Bearer ${tokens.accessToken}` }, data: {},
    });
    expect(denied.status()).toBe(401);
  }
});
