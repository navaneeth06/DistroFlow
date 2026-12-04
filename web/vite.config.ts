import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

export default defineConfig({
  plugins: [react()],
  server: {
    // Same origin in dev, so the API needs no CORS setup.
    proxy: {
      '/api': 'http://localhost:5035',
      '/media': 'http://localhost:5035',
    },
  },
})
