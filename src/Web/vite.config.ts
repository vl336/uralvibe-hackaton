import fs from 'node:fs';
import basicSsl from '@vitejs/plugin-basic-ssl';
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

const devCert = process.env.VITE_DEV_CERT;
const devKey = process.env.VITE_DEV_KEY;
const hasCustomCert = Boolean(devCert && devKey && fs.existsSync(devCert) && fs.existsSync(devKey));
const useBasicSsl = process.env.VITE_DEV_HTTPS === 'true' && !hasCustomCert;

export default defineConfig({
  plugins: useBasicSsl ? [react(), basicSsl()] : [react()],
  resolve: {
    tsconfigPaths: true,
  },
  server: {
    https:
      hasCustomCert && devCert && devKey
        ? {
            cert: fs.readFileSync(devCert),
            key: fs.readFileSync(devKey),
          }
        : undefined,
    proxy: {
      '/api': {
        target: 'http://localhost:5050',
        ws: true,
      },
    },
  },
});
