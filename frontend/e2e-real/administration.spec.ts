import { expect, test } from '@playwright/test';
import { origin, realLogin } from './real-login';

function syntheticOrganization(variable: string): string {
  const id = process.env[variable];
  if (!id || !/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(id))
    throw new Error(`A synthetic organization GUID must be supplied in ${variable}.`);
  return id;
}

test('global administrator can enter and leave a company, and manage users without modifying records', async ({ context, page }) => {
  const organization = process.env['TRAMAVIREL_E2E_GLOBAL_ORG_NAME'];
  if (!organization) throw new Error('Synthetic organization name is required.');
  await realLogin(context, page, 'TRAMAVIREL_E2E_GLOBAL');
  await page.goto('/organizaciones');
  await expect(page.getByRole('heading', { name: 'Organizaciones', exact: true })).toBeVisible();
  const row = page.getByRole('row').filter({ hasText: organization });
  await expect(row).toHaveCount(1);
  await row.getByRole('button', { name: 'Ingresar', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Panel principal' })).toBeVisible();
  await page.getByRole('button', { name: 'Menú de usuario' }).click();
  await page.getByRole('menuitem', { name: 'Salir de organización' }).click();
  await expect(page.getByRole('heading', { name: 'Organizaciones', exact: true })).toBeVisible();
  await page.goto('/dashboard');
  await expect(page).toHaveURL(/\/organizaciones$/);
  await page.goto('/usuarios');
  await expect(page.getByRole('heading', { name: 'Usuarios', exact: true })).toBeVisible();
  const table = page.getByRole('table', { name: 'Gestión de usuarios' });
  const selection = table.locator('tbody input[type=checkbox]:enabled').first();
  await expect(selection).toBeVisible();
  await expect(selection).not.toBeChecked();
  const userRow = selection.locator('xpath=ancestor::tr');
  await userRow.locator('td').nth(1).click();
  await expect(selection).toBeChecked();
  await userRow.locator('td').nth(1).click();
  await expect(selection).not.toBeChecked();
  await page.getByRole('button', { name: 'Menú de usuario' }).click();
  await page.getByRole('menuitem', { name: 'Cerrar sesión' }).click();
  await expect(page).toHaveURL(/\/auth\/login$/);
});

test('company administrator cannot open another company or global administration', async ({ context, page }) => {
  const own = syntheticOrganization('TRAMAVIREL_E2E_COMPANY_ORG_ID');
  const other = syntheticOrganization('TRAMAVIREL_E2E_COMPANY_OTHER_ORG_ID');
  if (own.toLowerCase() === other.toLowerCase()) throw new Error('Organizations must differ.');
  await realLogin(context, page, 'TRAMAVIREL_E2E_COMPANY');
  await page.goto('/dashboard');
  // Fixture: a company administrator with exactly one active membership, in the own organization.
  await expect(page.getByRole('heading', { name: 'Panel principal' })).toBeVisible();
  await page.goto(`/organizaciones/${own}/usuarios`);
  await expect(page.getByRole('heading', { name: 'Usuarios', exact: true })).toBeVisible();
  await page.goto(`/organizaciones/${other}/usuarios`);
  await expect(page).toHaveURL(/\/403$/);
  await expect(page.getByRole('heading', { name: '403', exact: true })).toBeVisible();
  await page.goto('/usuarios');
  await expect(page).toHaveURL(/\/403$/);
  await expect(page.getByRole('heading', { name: '403', exact: true })).toBeVisible();
  // The standalone forbidden page is deliberately outside the authenticated shell.
  // Recover the authorized context before exercising the real shell's logout menu.
  await page.goto('/dashboard');
  await expect(page.getByRole('heading', { name: 'Panel principal' })).toBeVisible();
  await page.getByRole('button', { name: 'Menú de usuario' }).click();
  const logoutResponse = page.waitForResponse((response) =>
    response.url() === `${origin}/auth-api/api/auth/logout` && response.request().method() === 'POST');
  await page.getByRole('menuitem', { name: 'Cerrar sesión' }).click();
  expect((await logoutResponse).status()).toBe(204);
  await expect(page).toHaveURL(/\/auth\/login$/);
  await page.goto('/dashboard');
  await expect(page).toHaveURL(/\/auth\/login$/);
});
