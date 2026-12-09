import process from 'node:process'
import react from '@vitejs/plugin-react'
import { defineConfig, loadEnv } from 'vite'

// https://vite.dev/config/
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '')

  return {
    plugins: [react()],
    server: {
      // Con `npm run dev` las llamadas a /api/... van al backend (RFC-010), igual
      // que hace Nginx en Docker. Por defecto, `dotnet run --launch-profile http`.
      proxy: {
        '/api': {
          target: env.SENSE_API_URL || 'http://localhost:5243',
          changeOrigin: true,
        },
      },
    },
    test: {
      environment: 'jsdom',
    },
  }
})
