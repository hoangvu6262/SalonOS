import { test, expect } from '@playwright/test'
import { workspace, ok } from './workspace'
test('only toggleable features change and disabling requires confirmation', async ({ page }) => {
    await workspace(page, ['administration.manage_features'])
    await page.route('**/api/v1/organizations/*/features', r =>
        ok(r, [
            { code: 'administration', isEnabled: true, isToggleable: false, version: 1 },
            { code: 'customers', isEnabled: true, isToggleable: true, version: 3 },
        ])
    )
    const writes: unknown[] = []
    await page.route('**/api/v1/organizations/*/features/customers', r => {
        writes.push(r.request().postDataJSON())
        return ok(r, { code: 'customers', isEnabled: false, isToggleable: true, version: 4 })
    })
    await page.goto('/#features')
    await expect(page.getByText('Always on')).toBeVisible()
    await page.getByRole('button', { name: 'Account', exact: true }).click()
    await expect(page.getByRole('menuitem', { name: 'Features' })).toBeVisible()
    await expect(page.getByRole('menuitem', { name: 'Roles & permissions' })).toHaveCount(0)
    await page.keyboard.press('Escape')
    await page.getByLabel('Customers').click()
    await expect(page.getByRole('dialog')).toContainText('Maison Lily')
    expect(writes).toEqual([])
    await page.getByRole('button', { name: 'Disable', exact: true }).click()
    await expect.poll(() => writes).toEqual([{ isEnabled: false, expectedVersion: 3 }])
})
