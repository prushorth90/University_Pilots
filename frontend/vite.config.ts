import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      '/session': {
        target: 'http://localhost:5000',
        changeOrigin: true,
      },
      '/telemetry': {
        target: 'http://localhost:5000',
        changeOrigin: true,
      },
      '/hub': {
        target: 'http://localhost:5000',
        ws: true,
        changeOrigin: true,
      },
    },
  },
})
