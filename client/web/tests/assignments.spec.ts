import { test, expect } from '@playwright/test'
import { workspace, ok, chooseOption } from './workspace'
test('replacement targets a member branch independently of working branch', async ({ page }) => {
    await workspace(page, ['administration.manage_access'])
    await page.route('**/api/v1/organizations/*/roles', r =>
        ok(
            r,
            ['staff', 'reception'].map(id => ({ id, name: id, version: 1, permissions: [], isActive: true }))
        )
    )
    await page.route('**/api/v1/organizations/*/role-assignment-options', r =>
        ok(r, [{ memberId: 'mai', email: 'mai@example.com', branches: [{ id: 'B', name: 'Thảo Điền' }] }])
    )
    await page.route('**/api/v1/organizations/*/role-assignments', r =>
        ok(r, [{ id: 'link', memberId: 'mai', roleId: 'staff', version: 7, branchId: 'B' }])
    )
    await page.route('**/api/v1/organizations/*/members/mai/role-assignment', r => ok(r, r.request().postDataJSON()))
    await page.goto('/#assignments')
    await chooseOption(page, 'Branch', 'Branch A')
    await page.getByRole('button', { name: 'Assign role' }).click()
    await chooseOption(page, 'Member', 'mai@example.com')
    await chooseOption(page, 'Scope', 'Branch')
    await chooseOption(page, 'Member branch', 'Thảo Điền')
    await chooseOption(page, 'New role', 'reception')
    const request = page.waitForRequest(r => r.method() === 'PUT')
    await page.getByRole('button', { name: 'Replace role' }).click()
    expect((await request).postDataJSON()).toEqual({ roleId: 'reception', branchId: 'B', expectedVersion: 7 })
})
