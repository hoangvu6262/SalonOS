import { expect, test } from '@playwright/test'
import { chooseOption, ok, workspace } from './workspace'

const payrollCodesPath = '**/api/v1/organizations/*/payroll-codes'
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

test('employee search and compensation history work without payroll code access', async ({ page }) => {
    await workspace(
        page,
        ['employees.view', 'employees.add', 'employees.view_compensation', 'employees.edit_compensation'],
        ['employees', 'payroll']
    )
    const payrollRequests: string[] = []
    await page.route(payrollCodesPath + '**', route => {
        payrollRequests.push(route.request().url())
        return route.fulfill({ status: 403 })
    })
    await page.route('**/organizations/*/employees', route => ok(route, [employee]))
    await page.route('**/organizations/*/employees?search=An', route => ok(route, [employee]))
    await page.route('**/employees/emp/compensation', route =>
        ok(route, [
            {
                id: 'pay',
                payrollCodeId: 'ft',
                payrollCode: 'FT',
                revisionId: 'r1',
                monthlyAmount: 500,
                currency: 'JPY',
            },
        ])
    )
    await page.goto('/#employees')
    await expect(page.getByText(employee.fullName)).toBeVisible()
    await expect(page.getByRole('button', { name: 'Add employee' })).toHaveCount(0)
    await page.getByLabel('Search employees').fill('An')
    const searched = page.waitForResponse('**/employees?search=An')
    await page.getByRole('button', { name: 'Search', exact: true }).click()
    await searched
    await page.getByRole('button', { name: 'Manage employee' }).click()
    await page.getByRole('tab', { name: 'Compensation' }).click()
    await expect(page.getByText('FT', { exact: true })).toBeVisible()
    await expect(page.getByRole('combobox', { name: 'Payroll code' })).toHaveCount(0)
    expect(payrollRequests).toEqual([])
})

test('employee creation loads payroll codes on demand and can retry a failed lookup', async ({ page }) => {
    await workspace(
        page,
        ['employees.view', 'employees.add', 'employees.edit_compensation', 'payroll.manage_codes'],
        ['employees', 'payroll']
    )
    let reads = 0
    await page.route('**/organizations/*/employees', route => {
        if (route.request().method() === 'POST') return ok(route, { employee, invitationToken: 'token' })
        return ok(route, [employee])
    })
    await page.route(payrollCodesPath, route => {
        if (++reads === 1) return route.fulfill({ status: 500 })
        return ok(route, [{ id: 'ft', code: 'FT', isActive: true, latestRate: { id: 'r1', currency: 'JPY' } }])
    })
    await page.goto('/#employees')
    await expect(page.getByText(employee.fullName)).toBeVisible()
    expect(reads).toBe(0)
    await page.getByRole('button', { name: 'Add employee' }).click()
    const modal = page.getByRole('dialog')
    await expect(modal.getByRole('button', { name: 'Create' })).toBeDisabled()
    await page.getByRole('button', { name: 'Reload' }).click()
    await modal.getByLabel('Full name').fill(employee.fullName)
    await modal.getByLabel('Email').fill(employee.email)
    await modal.getByLabel('Phone').fill(employee.phone)
    await chooseOption(page, 'Branch', 'Branch A')
    await chooseOption(page, 'Payroll code', 'FT')
    const start = modal.getByLabel('Start date')
    await start.fill('2026-02-31')
    await modal.getByRole('button', { name: 'Create' }).click()
    await expect(start).toHaveAccessibleDescription('Enter a valid date (YYYY-MM-DD).')
    await start.fill('2028-02-29')
    const created = page.waitForRequest(r => r.url().endsWith('/employees') && r.method() === 'POST')
    await modal.getByRole('button', { name: 'Create' }).click()
    expect((await created).postDataJSON()).toMatchObject({
        startDate: '2028-02-29',
        compensation: { payrollCodeId: 'ft', revisionId: 'r1', effectiveFrom: '2028-02-29' },
    })
    await expect(modal.getByText('Invitation created')).toBeVisible()
    expect(reads).toBe(2)
})

test('manual termination dates are validated before asking for confirmation', async ({ page }) => {
    await workspace(page, ['employees.view', 'employees.edit'], ['employees'])
    await page.route('**/organizations/*/employees', route => ok(route, [employee]))
    await page.goto('/#employees')
    await page.getByRole('button', { name: 'Manage employee' }).click()
    await page.getByRole('tab', { name: 'Account' }).click()
    const date = page.getByLabel('Termination date')
    const submit = page.getByRole('button', { name: 'Terminate employment' })
    await date.fill('2026-02-31')
    await submit.click()
    await expect(date).toHaveAccessibleDescription('Enter a valid date (YYYY-MM-DD).')
    await date.fill('2028-02-29')
    await submit.click()
    await expect(page.getByText(/This closes active assignments/)).toBeVisible()
})

test('branch change checks the employment date and shows API date errors inline', async ({ page }) => {
    await workspace(page, ['employees.view', 'employees.edit'], ['employees'])
    await page.clock.setFixedTime(new Date('2026-12-09T18:30:00Z'))
    const requests: unknown[] = []
    await page.route(payrollCodesPath, route => route.fulfill({ status: 403 }))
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
    await date.fill('2027-02-29')
    await submit.click()
    await expect(date).toHaveAccessibleDescription('Nhập ngày hợp lệ theo định dạng YYYY-MM-DD.')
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

test('changing payroll code cannot submit a previous revision while loading or after failure', async ({ page }) => {
    await workspace(
        page,
        ['employees.view', 'employees.view_compensation', 'employees.edit_compensation', 'payroll.manage_codes'],
        ['employees', 'payroll']
    )
    await page.route('**/organizations/*/employees', r => ok(r, [employee]))
    await page.route(payrollCodesPath, r =>
        ok(
            r,
            ['A', 'B'].map(code => ({ id: code, code, isActive: true }))
        )
    )
    const rate = (id: string, currency: string) => ({ id, currency, effectiveFrom: '2026-01-01', monthlyAmount: '500' })
    await page.route('**/payroll-codes/A/revisions', r => ok(r, [rate('A1', 'JPY')]))
    let release!: () => void
    const waiting = new Promise<void>(resolve => {
        release = resolve
    })
    let deliverLate!: () => void
    const delayed = new Promise<void>(resolve => {
        deliverLate = resolve
    })
    let firstRead = true
    let failed = false
    await page.route('**/payroll-codes/B/revisions', async r => {
        if (firstRead) {
            firstRead = false
            await delayed
            return ok(r, [rate('B0', 'EUR')])
        }
        if (failed) return ok(r, [rate('B1', 'USD')])
        await waiting
        failed = true
        return r.fulfill({ status: 500 })
    })
    const writes: unknown[] = []
    await page.route('**/employees/emp/compensation', r => {
        if (r.request().method() === 'GET') return ok(r, [])
        writes.push(r.request().postDataJSON())
        return ok(r, {})
    })
    await page.goto('/#employees')
    await page.getByRole('button', { name: 'Manage employee' }).click()
    await page.getByRole('tab', { name: 'Compensation' }).click()
    await chooseOption(page, 'Payroll code', 'A')
    const revision = page.getByRole('combobox', { name: 'Rate revision' })
    await expect(revision).toContainText('JPY')
    await page.getByLabel('Effective from').fill('2027-01-04')
    await page.getByRole('tab', { name: 'Profile' }).click()
    await page.getByRole('tab', { name: 'Compensation' }).click()
    await expect(page.getByLabel('Effective from')).toHaveValue('2027-01-04')
    await expect(revision).toContainText('JPY')
    const started = page.waitForRequest('**/payroll-codes/B/revisions')
    await chooseOption(page, 'Payroll code', 'B')
    await started
    await chooseOption(page, 'Payroll code', 'A')
    await expect(revision).toContainText('JPY')
    deliverLate()
    await expect(revision).toContainText('JPY')
    await chooseOption(page, 'Payroll code', 'B')
    const apply = page.getByRole('button', { name: 'Apply compensation change' })
    await expect(apply).toBeDisabled()
    await expect(revision).not.toContainText('JPY')
    release()
    const retry = page.getByRole('button', { name: 'Reload' })
    await expect(retry).toBeVisible()
    await expect(apply).toBeDisabled()
    await page.getByLabel('Effective from').press('Enter')
    expect(writes).toHaveLength(0)
    await retry.click()
    await expect(revision).toContainText('USD')
    const effectiveFrom = page.getByLabel('Effective from')
    await effectiveFrom.fill('2026-02-31')
    await apply.click()
    await expect(effectiveFrom).toHaveAccessibleDescription('Enter a valid date (YYYY-MM-DD).')
    expect(writes).toHaveLength(0)
    await effectiveFrom.fill('2027-01-04')
    await apply.click()
    await expect.poll(() => writes).toEqual([expect.objectContaining({ payrollCodeId: 'B', revisionId: 'B1' })])
})
