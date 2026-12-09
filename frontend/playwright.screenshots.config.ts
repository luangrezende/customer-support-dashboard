import { defineConfig, devices } from '@playwright/test'
import base from './playwright.config.ts'

// README screenshots from the real stack; kept out of the default run (`npm run e2e:screenshots`).
export default defineConfig({
  ...base,
  projects: [
    {
      name: 'screenshots',
      testMatch: /screenshots\.spec\.ts/,
      use: { ...devices['Desktop Chrome'], viewport: { width: 1440, height: 900 } },
    },
  ],
})
