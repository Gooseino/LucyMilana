import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// Фронтенд на origin http://localhost:5173 - именно он указан в Cors:AllowedOrigins бэкенда
export default defineConfig({ plugins: [react()], server: { port: 5173, strictPort: true } });
