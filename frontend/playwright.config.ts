import os from 'node:os'
import path from 'node:path'
import { defineConfig, devices } from '@playwright/test'

// Other ports (E2E_API_PORT, E2E_WEB_PORT) let the suite run while the dev stack is up.
const API_PORT = Number(process.env.E2E_API_PORT ?? 5080)
const WEB_PORT = Number(process.env.E2E_WEB_PORT ?? 5173)
// An already deployed instance: it is used as is, and no local server starts.
const remoteUrl = process.env.E2E_BASE_URL
const webUrl = remoteUrl ?? `http://localhost:${WEB_PORT}`
const apiUrl = `http://localhost:${API_PORT}`

// Tests mutate data, so the API gets a throwaway database; reusing a running dev server would
// point them at real data, hence reuse is an explicit opt-in.
const reuseExistingServer = process.env.E2E_REUSE_SERVERS === '1'
const databaseFile = path.join(os.tmpdir(), `supportdesk-e2e-${API_PORT}.db`)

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
  webServer: remoteUrl ? [] : [
    {
      // --urls goes first: a bare switch such as --reset-db would take the next argument as its value.
      command: `dotnet run --project ../backend/src/SupportDesk.Api -- --urls=${apiUrl} --reset-db`,
      url: `${apiUrl}/api/team`,
      reuseExistingServer,
      timeout: 180_000,
      stdout: 'pipe',
      stderr: 'pipe',
      env: {
        ConnectionStrings__SupportDesk: `Data Source=${databaseFile}`,
        Assist__Mode: 'Rules',
        ASPNETCORE_ENVIRONMENT: 'Development',
        // One browser from one address creates tickets far faster than a person; the API's per-client limits would stop it.
        RateLimiting__Reads__PermitLimit: '100000',
        RateLimiting__Writes__PermitLimit: '100000',
      },
    },
    {
      // Vite refuses a second dev server for the same project unless told to; this one has its own port.
      command: 'npm run dev -- --bypass-lock',
      url: webUrl,
      reuseExistingServer,
      timeout: 60_000,
      env: { WEB_PORT: String(WEB_PORT), API_URL: apiUrl },
    },
  ],
})
