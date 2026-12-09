import { fileURLToPath, URL } from 'node:url'
import tailwindcss from '@tailwindcss/vite'
import vue from '@vitejs/plugin-vue'
import { defineConfig, type Plugin } from 'vitest/config'

/**
 * The Latin subset of Inter is the one font file every page needs, but the browser only finds it
 * after parsing the CSS. Preloading it from the HTML starts the download with the document.
 */
function preloadLatinFont(): Plugin {
  return {
    name: 'preload-latin-font',
    apply: 'build',
    transformIndexHtml: {
      order: 'post',
      handler(_html, context) {
        const file = Object.keys(context.bundle ?? {}).find((name) => /inter-latin-opsz-normal-.*\.woff2$/.test(name))
        if (!file) return
        return [
          { tag: 'link', attrs: { rel: 'preload', as: 'font', type: 'font/woff2', crossorigin: '', href: `/${file}` }, injectTo: 'head-prepend' },
        ]
      },
    },
  }
}

// The end-to-end suite overrides both so it can run next to a dev stack on the default ports.
const webPort = Number(process.env.WEB_PORT ?? 5173)
const apiUrl = process.env.API_URL ?? 'http://localhost:5080'
// A GitHub Codespace serves the forwarded port under *.app.github.dev, a host Vite refuses by default.
const allowedHosts = process.env.CODESPACES === 'true' ? ['.app.github.dev'] : undefined

export default defineConfig({
  plugins: [vue(), tailwindcss(), preloadLatinFont()],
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
