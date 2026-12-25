import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// Builds straight into the web host's wwwroot. In development, API calls are proxied to the .NET app.
export default defineConfig({
  plugins: [react()],
  // 0.78.0: no source maps, no comments, minified names – the shipped screens give little away (ADR 0095).
  build: { outDir: '../wwwroot', emptyOutDir: true, sourcemap: false, minify: 'esbuild' },
  esbuild: { legalComments: 'none', drop: ['debugger'] },
  server: { proxy: { '/api': 'http://localhost:5080', '/health': 'http://localhost:5080' } },
});
