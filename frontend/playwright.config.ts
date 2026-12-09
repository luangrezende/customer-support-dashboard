import os from 'node:os'
import path from 'node:path'
import { defineConfig, devices } from '@playwright/test'

const API_PORT = 5080
const WEB_PORT = 5173
const webUrl = `http://localhost:${WEB_PORT}`
const apiUrl = `http://localhost:${API_PORT}`

// Tests mutate data, so the API gets a throwaway database; reusing a running dev server would
// point them at real data, hence reuse is an explicit opt-in.
const reuseExistingServer = process.env.E2E_REUSE_SERVERS === '1'
const databaseFile = path.join(os.tmpdir(), 'supportdesk-e2e.db')

const chromium = devices['Desktop Chrome']

export default defineConfig({
  testDir: './e2e',
  // One shared database: specs create the tickets they change, and run one at a time.
  fullyParallel: false,
  workers: 1,
  forbidOnly: Boolean(process.env.CI),
  retries: 0,
  reporter: process.env.CI ? [['list'], ['html', { open: 'never' }]] : 'list',
  outputDir: 'test-results',
  use: {
    baseURL: webUrl,
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
  },
  projects: [
    {
      name: 'desktop',
      testIgnore: [/mobile\.spec\.ts/, /screenshots\.spec\.ts/],
      use: { ...chromium, viewport: { width: 1440, height: 900 } },
    },
    {
      name: 'mobile',
      testMatch: /mobile\.spec\.ts/,
      use: { ...chromium, viewport: { width: 390, height: 844 }, isMobile: true, hasTouch: true },
    },
  ],
  webServer: [
    {
      command: 'dotnet run --project ../backend/src/SupportDesk.Api -- --reset-db',
      url: `${apiUrl}/api/team`,
      reuseExistingServer,
      timeout: 180_000,
      stdout: 'pipe',
      stderr: 'pipe',
      env: {
        ConnectionStrings__SupportDesk: `Data Source=${databaseFile}`,
        Assist__Mode: 'Rules',
        ASPNETCORE_ENVIRONMENT: 'Development',
      },
    },
    {
      command: 'npm run dev',
      url: webUrl,
      reuseExistingServer,
      timeout: 60_000,
    },
  ],
})
