import { fileURLToPath, URL } from 'node:url'
import { defineConfig, loadEnv } from 'vite'
import react from '@vitejs/plugin-react'

const developmentServer = {
    port: 3000,
    defaultApiTarget: 'http://localhost:5023',
    healthPrefix: '/health',
    apiPrefix: '/api',
    hubPrefix: '/hubs',
} as const

export default defineConfig(({ mode }) => {
    const env = loadEnv(mode, process.cwd(), '')
    const target = env.API_PROXY_TARGET || developmentServer.defaultApiTarget
    return {
        plugins: [react()],
        resolve: { alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) } },
        server: {
            host: '127.0.0.1',
            port: developmentServer.port,
            strictPort: true,
            proxy: {
                [developmentServer.healthPrefix]: { target },
                [developmentServer.apiPrefix]: { target },
                [developmentServer.hubPrefix]: { target, ws: true },
            },
        },
    }
})
