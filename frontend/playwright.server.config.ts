import { defineConfig, devices } from '@playwright/test'

const isCi = Boolean(process.env.CI)

/**
 * End-to-end tests against the real API and a database filled with the demo data: the API serves the built
 * single page application, as in production. EB_E2E_URL is the address of the running API (default
 * http://localhost:8080) and EB_E2E_PASSWORD the password of the demo accounts.
 */
export default defineConfig({
  testDir: './e2e-server',
  outputDir: './e2e-server-results/artifacts',
  fullyParallel: false,
  workers: 1,
  forbidOnly: isCi,
  retries: 0,
  timeout: 90_000,
  reporter: [
    ['list'],
    ['html', { outputFolder: 'playwright-server-report', open: 'never' }],
    ['junit', { outputFile: 'e2e-server-results/e2e-server.xml' }],
  ],
  use: {
    baseURL: process.env.EB_E2E_URL ?? 'http://localhost:8080',
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
  },
  projects: [{ name: 'desktop', use: { ...devices['Desktop Chrome'] } }],
})
