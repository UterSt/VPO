// Test-only same-origin reverse proxy; production CORS is not modified.
import path from 'node:path';
import { pathToFileURL } from 'node:url';
const root = path.resolve(import.meta.dirname, '../../../wordition-ui');
const { default: react } = await import(pathToFileURL(path.join(root, 'node_modules/@vitejs/plugin-react/dist/index.js')).href);
const { default: tailwindcss } = await import(pathToFileURL(path.join(root, 'node_modules/tailwindcss/lib/index.js')).href);
const { default: autoprefixer } = await import(pathToFileURL(path.join(root, 'node_modules/autoprefixer/lib/autoprefixer.js')).href);
const { default: theme } = await import(pathToFileURL(path.join(root, 'tailwind.config.js')).href);
export default {
  root,
  plugins: [react()],
  resolve: { alias: { '@': path.join(root, 'src') } },
  css: { postcss: { plugins: [tailwindcss({ ...theme, content: [path.join(root, 'index.html'),path.join(root, 'src/**/*.{ts,tsx}')] }), autoprefixer()] } },
  server: { host: '127.0.0.1', port: 4173, strictPort: true,
    proxy: { '/api': { target: 'http://127.0.0.1:5099', changeOrigin: true } } }
};
