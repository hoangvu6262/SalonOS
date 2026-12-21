import { test, expect } from '@playwright/test'

for (const width of [360, 1280]) {
    test('keeps validation and input at ' + width, async ({ page }) => {
        await page.setViewportSize({ width, height: 800 })
        await page.route('**/api/auth/session', r => r.fulfill({ status: 401 }))
        await page.goto('/')
        const vietnamese = page.getByRole('button', { name: 'Tiếng Việt' })
        await expect(vietnamese).toHaveAttribute('aria-pressed', 'true')
        await expect(vietnamese).toHaveCSS('border-top-left-radius', '999px')
        await page.locator('#email').fill('mail@example.com')
        await page.getByRole('button', { name: 'Đăng nhập' }).click()
        await expect(page.getByText('Vui lòng nhập mật khẩu.')).toBeVisible()
        const english = page.getByRole('button', { name: 'English' })
        await english.click()
        await expect(english).toHaveAttribute('aria-pressed', 'true')
        await expect(english).toHaveCSS('border-top-right-radius', '999px')
        await expect(page.locator('#email')).toHaveValue('mail@example.com')
        await expect(page.getByText('Enter your password.')).toBeVisible()
        await expect(page.locator('html')).toHaveAttribute('lang', 'en')
        expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true)
        await page.reload()
        await expect(page.locator('html')).toHaveAttribute('lang', 'en')
    })
}

test('sign-in retains browser credential autofill', async ({ page }) => {
    await page.route('**/api/auth/session', route => route.fulfill({ status: 401 }))
    await page.goto('/')
    await expect(page.locator('#email')).toHaveAttribute('autocomplete', 'username')
    await expect(page.locator('input[type=password]')).toHaveAttribute('autocomplete', 'current-password')
})
