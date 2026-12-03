import { test, expect } from '@playwright/test';

import { origin, realLogin } from './real-login';

test('real login, cookie refresh in another tab, logout and protected route rejection', async ({ context, page }) => {
  await realLogin(context, page, 'TRAMAVIREL_E2E');
  // The existing synthetic operator must not access global administration.
  await page.goto('/usuarios');
  await expect(page).toHaveURL(/\/403$/);
  await page.goto('/dashboard');
  // A multi-company operator must select a context; a single-company operator is already inside it.
  const picker = page.getByRole('heading', { name: 'Selecciona una organización' });
  const dashboard = page.getByRole('heading', { name: 'Panel principal' });
  await expect(picker.or(dashboard)).toBeVisible();
  if (await picker.isVisible()) {
    await page.getByRole('button', { name: /^Ingresar a / }).first().click();
  }
  await expect(page.getByRole('heading', { name: 'Panel principal' })).toBeVisible();
  await page.goto('/sesiones');
  await expect(page.getByRole('heading', { name: 'Mis sesiones' })).toBeVisible();
  await expect(page.getByText('Sesión de este dispositivo', { exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'Cerrar todas las sesiones' }).click();
  await page.getByRole('button', { name: 'Cancelar', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Mis sesiones' })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Cerrar todas las sesiones' })).toBeEnabled();

  await page.setViewportSize({ width: 390, height: 700 });
  const menu = page.getByRole('button', { name: 'Abrir menú' });
  await expect(menu).toBeVisible();
  await menu.click();
  const sidebar = page.locator('#orqelith-main-sidebar');
  await expect(sidebar).toBeVisible();
  await expect(sidebar.locator('a[href]').first()).toBeFocused();
  await page.keyboard.press('Escape');
  await expect(sidebar).not.toBeVisible();
  await expect(menu).toBeFocused();
  await page.setViewportSize({ width: 1280, height: 800 });
  const second = await context.newPage();
  const refreshResponse = second.waitForResponse((response) =>
    response.url() === `${origin}/auth-api/api/auth/refresh` && response.request().method() === 'POST');
  await second.goto('/organizaciones');
  expect((await refreshResponse).ok()).toBe(true);
  await expect(second.getByRole('button', { name: 'Menú de usuario' })).toBeVisible();
  await page.getByRole('button', { name: 'Menú de usuario' }).click();
  const logoutResponse = page.waitForResponse((response) =>
    response.url() === `${origin}/auth-api/api/auth/logout` && response.request().method() === 'POST');
  await page.getByRole('menuitem', { name: 'Cerrar sesión' }).click();
  expect((await logoutResponse).ok()).toBe(true);
  await expect(page).toHaveURL(/\/auth\/login$/);
  // A protected reload must reject the revoked real session even if background polling has not run.
  await second.bringToFront();
  await second.goto('/usuarios');
  await expect(second).toHaveURL(/\/auth\/login$/);
});
