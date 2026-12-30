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
    await expect(dialog.getByLabel('Employees providing this service')).toHaveCount(0)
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

test('long service tables scroll independently of the page and column headings', async ({ page }) => {
    await workspace(page, ['services.view'], ['services'])
    await page.route('**/organizations/*/services*', r =>
        ok(r, {
            items: Array.from({ length: 50 }, (_, i) => ({
                id: String(i),
                code: 'S' + i,
                name: 'Service ' + i,
                defaultMinutes: 30,
                isActive: true,
                version: 1,
                offering: null,
            })),
            organizationBuffer: 0,
            branchBuffer: null,
            bufferVersion: 0,
        })
    )
    await page.goto('/#services')
    const surface = page.locator('.admin-table-surface')
    const heading = page.getByRole('columnheader').first()
    await expect(heading).toBeVisible()
    await page.setViewportSize({ width: 1280, height: 844 })
    const top = await heading.evaluate(el => el.getBoundingClientRect().top)
    for (const width of [1280, 390]) {
        await page.setViewportSize({ width, height: 844 })
        await expect.poll(() => surface.evaluate(el => el.getBoundingClientRect().bottom)).toBeLessThanOrEqual(844)
        await surface.evaluate(el => {
            el.scrollTop = el.scrollHeight
        })
        await expect(page.getByText('Service 49', { exact: true })).toBeInViewport()
        await expect(page.getByText('Service 0', { exact: true })).not.toBeInViewport()
        await expect(page.locator('.app-shell__body')).toHaveJSProperty('scrollTop', 0)
        if (width === 1280) expect(await heading.evaluate(el => el.getBoundingClientRect().top)).toBeCloseTo(top, 0)
    }
})

test('branch managers can filter employees and keep earlier selections when saving', async ({ page }) => {
    await workspace(page, ['services.view', 'services.manage_branch', 'employees.view'], ['services', 'employees'])
    const ids = ['11111111-1111-4111-8111-111111111111', '22222222-2222-4222-8222-222222222222']
    await page.route('**/organizations/*/employees?*', r =>
        ok(
            r,
            ids.map((id, i) => ({ id, fullName: ['Mai', 'Linh'][i], code: 'EMP' + i }))
        )
    )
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
                    code: 'GEL',
                    name: 'Gel Nail',
                    defaultMinutes: 60,
                    isActive: true,
                    version: 1,
                    offering: { enabled: true, employeeIds: [ids[0]], expectedVersion: 1 },
                },
            ],
            organizationBuffer: 0,
            branchBuffer: null,
            bufferVersion: 0,
        })
    })
    await page.goto('/#services')
    await chooseOption(page, 'Branch', 'Branch A')
    await page.getByRole('tab', { name: 'Branch services' }).click()
    await page.getByRole('row').filter({ hasText: 'Gel Nail' }).getByRole('button', { name: 'Edit' }).click()
    const dialog = page.getByRole('dialog')
    await expect(dialog.getByRole('checkbox', { name: /Mai/ })).toBeChecked()
    await dialog.getByLabel('Search by code or name').fill('EMP1')
    await expect(dialog.getByRole('checkbox', { name: /Mai/ })).toHaveCount(0)
    await dialog.getByRole('checkbox', { name: /Linh/ }).check()
    await dialog.getByRole('button', { name: 'Save' }).click()
    await expect.poll(() => submitted).toMatchObject({ employeeIds: ids })
})
