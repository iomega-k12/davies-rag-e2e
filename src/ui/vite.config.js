import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

export default defineConfig({
  plugins: [react()],
  server: {
    port: 3000,
    strictPort: true,
    // In the container, nginx does the same. The browser sees one address, so no cross-origin rules are needed.
    proxy: { '/api': 'http://127.0.0.1:5080' },
  },
  test: {
    environment: 'jsdom',
    setupFiles: './tests/setup.js',
    css: { modules: { classNameStrategy: 'non-scoped' } },
  },
});
