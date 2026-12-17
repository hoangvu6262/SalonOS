import { defineConfig } from '@playwright/test'

const port = 3105
const baseURL = `http://127.0.0.1:${port}`
export default defineConfig({
    testDir: './tests',
    outputDir: '../../artifacts/playwright',
    use: { baseURL, browserName: 'chromium', trace: 'retain-on-failure' },
    webServer: { command: `npm run dev -- --port ${port}`, url: baseURL, reuseExistingServer: false },
})
