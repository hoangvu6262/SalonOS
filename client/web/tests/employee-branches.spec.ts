import { expect, test } from '@playwright/test'
import { ok, workspace } from './workspace'

test('branch change checks the employment date and shows API date errors inline', async ({ page }) => {
    await workspace(page, ['employees.view', 'employees.edit'], ['employees'])
    await page.clock.setFixedTime(new Date('2026-12-09T18:30:00Z'))
    const employee = {
        id: 'emp',
        code: 'NV01',
        fullName: 'An Nguyen',
        email: 'an@example.com',
        phone: '0901234567',
        startDate: '2026-12-10',
        terminationDate: null,
        version: 3,
        branches: [{ id: 'a', branchId: 'A', branchName: 'Branch A', effectiveFrom: '2026-12-10', effectiveTo: null }],
    }
    const requests: unknown[] = []
    await page.route('**/api/v1/organizations/*/payroll-codes', route => ok(route, []))
    await page.route('**/api/v1/organizations/*/employees', route => ok(route, [employee]))
    await page.route('**/api/v1/organizations/*/employees/emp/branches', route => {
        requests.push(route.request().postDataJSON())
        if (requests.length > 2) return ok(route, employee)
        if (requests.length === 2)
            return route.fulfill({
                status: 409,
                json: {
                    success: false,
                    error: { code: 'employees.assignment_overlap', message: 'Overlap', traceId: 'test' },
                },
            })
        return route.fulfill({
            status: 400,
            json: {
                success: false,
                error: {
                    code: 'employees.invalid',
                    message: 'Check the employee fields.',
                    fieldErrors: { effectiveFrom: ['employees.assignment_outside_employment'] },
                    traceId: 'test',
                },
            },
        })
    })
    await page.goto('/#employees')
    await page.getByRole('button', { name: 'Tiếng Việt' }).click()
    await page.getByRole('button', { name: 'Quản lý nhân viên' }).click()
    const modal = page.getByRole('dialog')
    await modal.getByRole('tab', { name: 'Chi nhánh' }).click()
    await modal.getByRole('combobox').click()
    await page.getByRole('option', { name: 'Branch A' }).click()
    await expect(modal.getByText(/Nhân viên đã được phân công/)).toBeVisible()
    await expect(modal.getByRole('button', { name: 'Áp dụng thay đổi chi nhánh' })).toBeDisabled()
    await modal.getByRole('combobox').click()
    await page.getByRole('option', { name: 'Branch B' }).click()
    const date = modal.getByLabel('Hiệu lực từ')
    const submit = modal.getByRole('button', { name: 'Áp dụng thay đổi chi nhánh' })
    await expect(date).toHaveValue('2026-12-10')
    await date.fill('2026-12-09')
    await submit.click()
    await expect(date).toHaveAccessibleDescription('Chọn ngày từ 10/12/2026 trở đi.')
    await expect(date).toHaveAttribute('aria-invalid', 'true')
    await expect(date).toHaveAttribute('min', employee.startDate)
    expect(requests).toHaveLength(0)
    await date.fill(employee.startDate)
    await submit.click()
    await expect(date).toHaveAccessibleDescription(/Ngày hiệu lực nằm ngoài thời gian làm việc/)
    await expect(modal.getByRole('alert')).toHaveCount(0)
    await date.fill('2026-12-11')
    await expect(date).toHaveAttribute('aria-invalid', 'false')
    await submit.click()
    await expect(modal.getByRole('alert')).toContainText('Thời gian áp dụng trùng với phân công')
    await date.fill('2026-12-12')
    await expect(modal.getByRole('alert')).toHaveCount(0)
    await submit.click()
    await expect(modal).toBeHidden()
    expect(requests).toEqual(
        [employee.startDate, '2026-12-11', '2026-12-12'].map(effectiveFrom => ({
            effectiveFrom,
            branchIds: ['B'],
            expectedVersion: employee.version,
        }))
    )
})

test('advancing a scheduled start is explicit and retains the selected branch after cancel', async ({ page }) => {
    await workspace(page, ['employees.view', 'employees.edit'], ['employees'])
    await page.clock.setFixedTime(new Date('2026-12-19T19:00:00Z'))
    const employee = {
        id: 'emp',
        code: 'NV02',
        fullName: 'An Nguyen',
        email: 'an@example.com',
        phone: '0901234567',
        startDate: '2027-01-01',
        terminationDate: null,
        version: 2,
        branches: [{ id: 'a', branchId: 'A', branchName: 'Branch A', effectiveFrom: '2027-01-01', effectiveTo: null }],
    }
    const requests: unknown[] = []
    await page.route('**/api/v1/organizations/*/payroll-codes', route => ok(route, []))
    await page.route('**/api/v1/organizations/*/employees', route => ok(route, [employee]))
    await page.route('**/api/v1/organizations/*/employees/emp/branches', route => {
        requests.push(route.request().postDataJSON())
        return ok(route, employee)
    })
    await page.goto('/#employees')
    await page.getByRole('button', { name: 'Manage employee' }).click()
    const modal = page.getByRole('dialog', { name: /Manage employee/ })
    await modal.getByRole('button', { name: 'Start earlier' }).click()
    await expect(modal.getByRole('combobox')).toHaveText('Branch A')
    const date = modal.getByLabel('Effective from')
    await expect(date).toHaveValue('2026-12-20')
    await expect(date).toHaveAttribute('min', '2026-12-20')
    await date.fill('2026-12-21')
    const apply = modal.getByRole('button', { name: 'Apply branch change' })
    await apply.click()
    const confirm = page.getByRole('dialog', { name: 'Move the start date earlier?' })
    await expect(confirm).toContainText('12/21/2026')
    await confirm.getByRole('button', { name: 'Cancel' }).click()
    await expect(date).toHaveValue('2026-12-21')
    expect(requests).toHaveLength(0)
    await apply.click()
    await confirm.getByRole('button', { name: 'Update both dates' }).click()
    await expect(modal).toBeHidden()
    expect(requests).toEqual([
        { branchIds: ['A'], effectiveFrom: '2026-12-21', expectedVersion: 2, advanceStartDate: true },
    ])
})
