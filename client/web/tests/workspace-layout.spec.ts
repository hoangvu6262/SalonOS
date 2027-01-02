import { expect, test } from '@playwright/test'
import { ok, workspace } from './workspace'

test('workspace tables use available width and headers remain visible during scrolling', async ({ page }) => {
    await page.setViewportSize({ width: 1760, height: 720 })
    await workspace(page, ['administration.manage_access', 'administration.manage_features'])
    await page.route('**/api/v1/organizations/*/roles', route =>
        ok(
            route,
            Array.from({ length: 36 }, (_, index) => ({
                id: String(index),
                name: 'Role ' + index,
                isActive: true,
                version: 1,
                permissions: [],
            }))
        )
    )
    await page.route('**/api/v1/organizations/*/permission-catalog', route => ok(route, []))
    await page.goto('/#roles')

    const table = page.getByRole('table', { name: 'Roles & permissions' })
    const firstRow = table.getByRole('row').nth(1)
    await expect(firstRow.getByRole('button', { name: 'Edit role', exact: true })).toBeVisible()
    const dimensions = await table.evaluate(element => {
        const viewport = element.closest('.app-shell__body')
        if (!viewport) throw new Error('Missing workspace scroll region')
        const styles = getComputedStyle(viewport)
        const available = viewport.clientWidth - parseFloat(styles.paddingLeft) - parseFloat(styles.paddingRight)
        return { available, width: element.getBoundingClientRect().width }
    })
    expect(dimensions.width).toBeGreaterThan(1408)
    expect(Math.abs(dimensions.width - dimensions.available)).toBeLessThan(3)

    const header = page.locator('.app-shell__header')
    const toolbar = page.getByRole('heading', { name: 'Roles & permissions', exact: true })
    const initial = await header.boundingBox()
    const viewport = page.locator('.app-shell__body')
    const surface = page.locator('.admin-table-surface')
    const column = table.getByRole('columnheader').first()
    const columnY = await column.evaluate(el => el.getBoundingClientRect().top)
    await surface.evaluate(element => {
        element.scrollTop = 550
    })
    await expect.poll(() => surface.evaluate(element => element.scrollTop)).toBeGreaterThan(300)
    await expect(viewport).toHaveJSProperty('scrollTop', 0)
    await expect(firstRow).not.toBeInViewport()
    expect(await column.evaluate(el => el.getBoundingClientRect().top)).toBeCloseTo(columnY, 0)
    expect((await header.boundingBox())?.y).toBe(initial?.y)
    expect((await toolbar.boundingBox())?.y).toBeLessThan(150)
    await expect(page.getByRole('link', { name: 'Roles & permissions' })).toHaveCount(0)
    const account = page.getByRole('button', { name: 'Account', exact: true })
    await account.focus()
    await page.keyboard.press('Enter')
    const current = page.getByRole('menuitem', { name: 'Roles & permissions' })
    await expect(current).toHaveAttribute('aria-current', 'page')
    await expect(current).toBeFocused()
    await page.keyboard.press('Escape')
    await expect(account).toBeFocused()

    await page.setViewportSize({ width: 360, height: 720 })
    await expect(page.getByRole('button', { name: 'Menu', exact: true })).toBeVisible()
    expect(await viewport.evaluate(element => element.scrollWidth)).toBeLessThanOrEqual(360)
    await surface.evaluate(element => {
        element.scrollTop = 0
    })
    await firstRow.getByRole('button', { name: 'Edit role', exact: true }).click()
    const editor = page.getByRole('dialog', { name: 'Edit role', exact: true })
    await expect(editor.getByLabel('Role name')).toHaveValue('Role 0')
    await expect(editor.getByRole('button', { name: 'Save', exact: true })).toBeVisible()
    const modalBox = await editor.boundingBox()
    expect(modalBox?.width).toBe(360)
    await editor.getByRole('button', { name: 'Close', exact: true }).click()
    await expect(editor).toBeHidden()
    await expect(firstRow.getByRole('button', { name: 'Edit role', exact: true })).toBeFocused()

    let disableRequests = 0
    await page.route('**/api/v1/organizations/*/roles/*/disable', route => {
        disableRequests++
        return ok(route, {})
    })
    await firstRow.getByRole('button', { name: 'Disable role', exact: true }).click()
    const confirmation = page.getByRole('dialog', { name: 'Disable role', exact: true })
    await expect(confirmation).toContainText('Role 0')
    await confirmation.getByRole('button', { name: 'Cancel', exact: true }).click()
    await expect(confirmation).toBeHidden()
    expect(disableRequests).toBe(0)
})
