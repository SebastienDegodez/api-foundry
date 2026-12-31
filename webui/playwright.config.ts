import { defineConfig } from '@playwright/test';

// End-to-end run: global-setup.ts starts one Microcks container serving e2e/foundry-api.yaml, then `vite preview`
// of the built page with /api proxied to the mock. No webServer: Playwright would start it before the global setup.
export default defineConfig({
  testDir: './e2e',
  globalSetup: './e2e/global-setup.ts',
  workers: 1,
  fullyParallel: false,
  timeout: 120_000,
  reporter: [['list'], ['html', { outputFolder: 'playwright-report', open: 'never' }], ['./e2e/skraft-visuals-reporter.ts']],
  outputDir: 'test-results',
  use: {
    baseURL: process.env.FOUNDRY_PREVIEW_URL ?? 'http://localhost:4173',
    timezoneId: 'UTC',
    locale: 'en-US',
    trace: 'retain-on-failure',
    video: 'retain-on-failure'
  },
  // A @visual journey runs once in each theme, for its screenshots; every other one once.
  projects: [
    { name: 'chromium', grepInvert: /@visual/, use: { browserName: 'chromium' } },
    { name: 'light', grep: /@visual/, use: { browserName: 'chromium', colorScheme: 'light' } },
    { name: 'dark', grep: /@visual/, use: { browserName: 'chromium', colorScheme: 'dark' } }
  ]
});
