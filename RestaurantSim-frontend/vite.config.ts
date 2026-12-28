import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'

export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    proxy: {
      '/auth': {
        target: 'http://localhost:5176',
        changeOrigin: true,
      },
      '/sessions': {
        target: 'http://localhost:5176',
        changeOrigin: true,
      },
      '/teams': {
        target: 'http://localhost:5176',
        changeOrigin: true,
      },
      "/hubs": {
        target: "http://localhost:5176",
        changeOrigin: true,
        ws:true,
      },

      // TEMPORARY: Calculation preview proxy.
'/api/preview': {
  target: 'http://localhost:5176',
  changeOrigin: true,
},
//.................
    },
  },
})