import { test, expect } from '@playwright/test'
import { workspace, ok } from './workspace'
test('new role survives language changes and submits technical codes', async ({ page }) => {
    await workspace(page, ['administration.manage_access', 'customers.view'])
    await page.route('**/api/v1/organizations/*/permission-catalog', r =>
        ok(r, [{ code: 'customers.view', featureCode: 'customers', displayKey: 'permissions.customers.view' }])
    )
    await page.route('**/api/v1/organizations/*/roles', r =>
        r.request().method() === 'GET'
            ? ok(r, [])
            : ok(r, { ...r.request().postDataJSON(), id: 'role', isActive: true, version: 1 })
    )
    await page.goto('/#roles')
    await page.getByRole('button', { name: 'Create role' }).click()
    await page.getByLabel('Role name').fill('Lễ tân')
    await page.getByLabel('View customers').check()
    await page.getByRole('button', { name: 'Tiếng Việt' }).click()
    await expect(page.getByLabel('Tên vai trò')).toHaveValue('Lễ tân')
    await expect(page.getByLabel('Xem khách hàng')).toBeChecked()
    const write = page.waitForRequest(r => r.url().endsWith('/roles') && r.method() === 'POST')
    await page.getByRole('button', { name: 'Lưu', exact: true }).click()
    expect((await write).postDataJSON()).toEqual({ name: 'Lễ tân', permissions: ['customers.view'] })
})

test('a localized stale version error preserves the role draft', async ({ page }) => {
    await workspace(page, ['administration.manage_access'])
    await page.route('**/api/v1/organizations/*/permission-catalog', r => ok(r, []))
    await page.route('**/api/v1/organizations/*/roles', r =>
        ok(r, [{ id: 'role', name: 'Reception', permissions: [], isActive: true, version: 1 }])
    )
    await page.route('**/api/v1/organizations/*/roles/role', r =>
        r.fulfill({ status: 409, json: { success: false, error: { code: 'roles.stale_version' } } })
    )
    await page.goto('/#roles')
    await page.getByRole('button', { name: 'Edit role' }).click()
    await page.getByLabel('Role name').fill('Lễ tân')
    await page.getByRole('button', { name: 'Save', exact: true }).click()
    await expect(page.getByText('This record has changed. Reload before saving.')).toBeVisible()
    await page.getByRole('button', { name: 'Tiếng Việt' }).click()
    await expect(page.getByText('Dữ liệu đã thay đổi. Hãy tải lại trước khi lưu.')).toBeVisible()
    await expect(page.getByLabel('Tên vai trò')).toHaveValue('Lễ tân')
    await expect(page.getByRole('button', { name: 'Lưu', exact: true })).toBeDisabled()
})
