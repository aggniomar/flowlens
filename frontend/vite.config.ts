import { fileURLToPath, URL } from 'node:url'
import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), tailwindcss()],
  resolve: {
    alias: {
      '@': fileURLToPath(new URL('./src', import.meta.url)),
    },
  },
  server: {
    port: 5173,
    strictPort: true,
    // Same-origin calls in development: the refresh cookie (SameSite=Strict, path /api/v1/auth) just works.
    proxy: {
      '/api': 'http://localhost:5062',
      '/health': 'http://localhost:5062',
    },
  },
})
