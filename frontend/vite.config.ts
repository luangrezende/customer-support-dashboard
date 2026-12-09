import { fileURLToPath, URL } from 'node:url'
import tailwindcss from '@tailwindcss/vite'
import vue from '@vitejs/plugin-vue'
import { defineConfig } from 'vitest/config'

// The end-to-end suite overrides both so it can run next to a dev stack on the default ports.
const webPort = Number(process.env.WEB_PORT ?? 5173)
const apiUrl = process.env.API_URL ?? 'http://localhost:5080'
// A GitHub Codespace serves the forwarded port under *.app.github.dev, a host Vite refuses by default.
const allowedHosts = process.env.CODESPACES === 'true' ? ['.app.github.dev'] : undefined

export default defineConfig({
  plugins: [vue(), tailwindcss()],
  resolve: {
    alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) },
  },
  server: {
    port: webPort,
    strictPort: true,
    allowedHosts,
    proxy: { '/api': apiUrl },
  },
  test: {
    environment: 'jsdom',
    include: ['src/**/*.spec.ts'],
    restoreMocks: true,
    unstubGlobals: true,
  },
})
