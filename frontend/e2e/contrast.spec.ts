import { test, expect } from '@playwright/test';

test('login controls and links use accessible contrast in both corporate themes', async ({ page, context }) => {
  await context.route('**/*', async (route) => {
    const url = new URL(route.request().url());
    if (url.origin !== 'http://127.0.0.1:4317' || /^\/(auth|clientes|cobros)-api(?:\/|$)/.test(url.pathname)) {
      await route.abort(); return;
    }
    await route.continue();
  });
  await page.goto('/auth/login');
  const field = page.locator('input[formcontrolname="email"]');
  await expect(field).toBeVisible();
  for (const dark of [false, true]) {
    await page.evaluate((value) => document.documentElement.classList.toggle('dark-theme', value), dark);
    const values = await page.evaluate(() => {
      const luminance = (color: string) => {
        const parts = color.match(/\d+(?:\.\d+)?/g);
        if (!parts || parts.length < 3) throw new Error('Unsupported computed color');
        const rgb = parts.slice(0, 3).map((part) => {
          const v = Number(part) / 255;
          return v <= 0.04045 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4;
        });
        return 0.2126 * rgb[0] + 0.7152 * rgb[1] + 0.0722 * rgb[2];
      };
      const ratio = (a: string, b: string) => {
        const values = [luminance(a), luminance(b)].sort((x, y) => y - x);
        return (values[0] + 0.05) / (values[1] + 0.05);
      };
      // Exercise the shared administrative field CSS independently of backend availability.
      const fixture = document.createElement('div');
      fixture.className = 'orq-form-fields';
      const adminInput = document.createElement('input');
      const adminSelect = document.createElement('select');
      fixture.append(adminInput, adminSelect);
      document.body.append(fixture);
      const get = (selector: string) => getComputedStyle(document.querySelector(selector)!);
      const input = get('input[formcontrolname="email"]');
      const button = get('button[type="submit"]');
      const link = get('a[href="/auth/confirmar-correo"]');
      const surface = get('mat-card');
      const administrative = [adminInput, adminSelect].map((element) => {
        const style = getComputedStyle(element);
        return Math.min(ratio(style.borderTopColor, style.backgroundColor),
          ratio(style.borderTopColor, getComputedStyle(document.body).backgroundColor));
      });
      const result = { border: ratio(input.borderTopColor, input.backgroundColor), adjacent: ratio(input.borderTopColor, surface.backgroundColor), link: ratio(link.color, surface.backgroundColor), button: ratio(button.color, button.backgroundColor), administrative };
      fixture.remove();
      return result;
    });
    for (const border of values.administrative) expect(border).toBeGreaterThanOrEqual(3);
    expect(values.border).toBeGreaterThanOrEqual(3);
    expect(values.adjacent).toBeGreaterThanOrEqual(3);
    expect(values.link).toBeGreaterThanOrEqual(4.5);
    expect(values.button).toBeGreaterThanOrEqual(4.5);
  }
});
