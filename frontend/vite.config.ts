import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// Big libraries go into their own files: they rarely change, so browsers keep them cached across deploys.
// Packages not listed here are placed automatically next to the pages that use them.
const chunkGroups: Record<string, RegExp> = {
  react: /[\\/]node_modules[\\/](react|react-dom|scheduler|react-router|react-router-dom|cookie|set-cookie-parser)[\\/]/,
  charts: /[\\/]node_modules[\\/](recharts|d3-[^\\/]+|victory-vendor|internmap|decimal\.js-light|eventemitter3|es-toolkit|immer|@reduxjs|redux|react-redux|reselect|redux-thunk)[\\/]/,
  bootstrap: /[\\/]node_modules[\\/](react-bootstrap|@restart|@popperjs|dom-helpers|react-transition-group|@react-aria|uncontrollable)[\\/]/,
}

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  build: {
    rollupOptions: {
      output: {
        manualChunks(id) {
          for (const [name, pattern] of Object.entries(chunkGroups)) {
            if (pattern.test(id)) return name
          }
          return undefined
        },
      },
    },
  },
})
