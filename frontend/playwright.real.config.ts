import { defineConfig, devices } from '@playwright/test';

if (process.env['TRAMAVIREL_REAL_E2E'] !== 'ISOLATED_TEST_DATABASES_CONFIRMED') {
  throw new Error('Real E2E requires explicit confirmation of the isolated test environment.');
}

export default defineConfig({
  testDir: './e2e-real',
  testMatch: '**/*.spec.ts',
  workers: 1,
  retries: 0,
  timeout: 60_000,
  reporter: [['list'], ['json', { outputFile: 'test-results/real-browser-results.json' }]],
  use: {
    baseURL: 'http://127.0.0.1:4318',
    serviceWorkers: 'block',
    trace: 'off',
    screenshot: 'off',
    video: 'off',
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
});
