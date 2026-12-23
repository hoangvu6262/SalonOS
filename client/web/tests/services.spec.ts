import { expect, test } from '@playwright/test'
import { workspace, ok, chooseOption } from './workspace'

test('service viewers cannot change defaults', async ({ page }) => {
    await workspace(page, ['services.view'], ['services'])
    await page.route('**/organizations/*/services*', r =>
        ok(r, {
            items: [
                {
                    id: 'gel',
                    code: 'GEL',
                    name: 'Gel Nail',
                    defaultMinutes: 60,
                    isActive: true,
                    version: 1,
                    offering: null,
                },
            ],
            organizationBuffer: 0,
            branchBuffer: null,
            bufferVersion: 0,
        })
    )
    await page.goto('/#services')
    await expect(page.getByText('Gel Nail').first()).toBeVisible()
    await expect(page.getByRole('button', { name: 'Add service' })).toHaveCount(0)
})

test('branch overrides preserve zero and hide the employee picker without directory access', async ({ page }) => {
    await workspace(page, ['services.view', 'services.manage_branch'], ['services'])
    let submitted: unknown
    await page.route('**/organizations/*/services**', r => {
        if (r.request().method() === 'PUT') {
            submitted = r.request().postDataJSON()
            return ok(r, 2)
        }
        return ok(r, {
            items: [
                {
                    id: 'gel',
                    name: 'Gel Nail',
                    code: 'GEL',
                    isActive: true,
                    defaultMinutes: 60,
                    version: 1,
                    offering: {
                        enabled: true,
                        durationMinutes: null,
                        bufferMinutes: null,
                        employeeIds: null,
                        expectedVersion: 1,
                    },
                },
            ],
            organizationBuffer: 15,
            branchBuffer: null,
            bufferVersion: 0,
        })
    })
    await page.goto('/#services')
    await chooseOption(page, 'Branch', 'Branch A')
    await page.getByRole('tab', { name: 'Branch services' }).click()
    await page.getByRole('row').filter({ hasText: 'Gel Nail' }).getByRole('button', { name: 'Edit' }).click()
    const dialog = page.getByRole('dialog')
    await expect(dialog.getByLabel('Qualified employees')).toHaveCount(0)
    await dialog.getByLabel('Cleanup (minutes)').fill('0')
    await dialog.getByRole('button', { name: 'Save' }).click()
    await expect
        .poll(() => submitted)
        .toMatchObject({ durationMinutes: null, bufferMinutes: 0, employeeIds: null, expectedVersion: 1 })
})

test('catalog editor validates duration and reloads a stale version', async ({ page }) => {
    await workspace(page, ['services.view', 'services.manage'], ['services'])
    let writes = 0
    await page.route('**/organizations/*/services**', r => {
        if (r.request().method() === 'PUT') {
            writes++
            return r.fulfill({ status: 409, json: { success: false, error: { code: 'services.stale_version' } } })
        }
        return ok(r, {
            items: [
                {
                    id: 'gel',
                    name: 'Gel Nail',
                    code: 'GEL',
                    isActive: true,
                    defaultMinutes: 60,
                    version: 1,
                    offering: null,
                },
            ],
            organizationBuffer: 0,
            branchBuffer: null,
            bufferVersion: 0,
        })
    })
    await page.goto('/#services')
    await page.getByRole('row').filter({ hasText: 'Gel Nail' }).getByRole('button', { name: 'Edit' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByLabel('Duration (minutes)').fill('-1')
    await dialog.getByRole('button', { name: 'Save' }).click()
    await expect(dialog.getByText('Enter a valid value.')).toBeVisible()
    expect(writes).toBe(0)
    await dialog.getByLabel('Duration (minutes)').fill('90')
    await dialog.getByRole('button', { name: 'Save' }).click()
    await dialog.getByRole('button', { name: 'Reload' }).click()
    await expect(dialog).toHaveCount(0)
    expect(writes).toBe(1)
})
