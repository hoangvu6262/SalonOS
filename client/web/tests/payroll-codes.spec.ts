import { expect, test, type Page } from '@playwright/test'
import { ok, workspace } from './workspace'

const payrollCodesPath = '**/api/v1/organizations/*/payroll-codes'
const grants = ['payroll.manage_codes']
const firstRate = {
    id: 'rate-1',
    effectiveFrom: '2027-01-01',
    currency: 'JPY',
    monthlyAmount: '240000',
    hourlyAmount: null,
    overtimeAmountPerHour: '1500',
    commissionMode: 'none',
    commissionValue: null,
}
const code = {
    id: 'code-id',
    code: 'FT-NAIL',
    description: 'Nail team',
    employmentType: 'full_time',
    isActive: true,
    version: 1,
    latestRate: firstRate,
}

async function fillCode(page: Page) {
    const dialog = page.getByRole('dialog', { name: 'Create payroll code' })
    await dialog.getByLabel('Code', { exact: true }).fill('FT-NAIL')
    await dialog.getByLabel('Description').fill('Nail team')
    await dialog.getByLabel('Effective from').fill('2027-01-01')
    await dialog.getByLabel('Currency').fill('jpy')
    await page.getByRole('option', { name: /^JPY ¥/ }).click()
    await expect(page.getByLabel('Currency', { exact: true })).toHaveValue('JPY')
    await expect(page.getByLabel('Monthly base').locator('..')).toContainText('JPY ¥')
    await dialog.getByLabel('Monthly base').fill('240000')
    await dialog.getByLabel('Overtime amount per hour').fill('1500')
    return dialog
}

test('create from an empty bilingual catalog and search for the new row', async ({ page }) => {
    await workspace(page, grants, ['payroll'])
    let items: (typeof code)[] = []
    await page.route(payrollCodesPath + '*', route => {
        if (route.request().method() === 'POST') {
            items = [code]
            return ok(route, code)
        }
        const query = new URL(route.request().url()).searchParams.get('search')?.toLowerCase() ?? ''
        return ok(
            route,
            items.filter(item => item.code.toLowerCase().includes(query))
        )
    })
    await page.goto('/#payroll-codes')
    await expect(page.getByText('This organization has no payroll codes.')).toBeVisible()
    await page.getByRole('button', { name: 'Create payroll code', exact: true }).click()
    const dialog = await fillCode(page)
    await dialog.getByRole('button', { name: 'Tiếng Việt' }).click()
    const vietnameseDialog = page.getByRole('dialog', { name: 'Tạo mã lương' })
    await expect(vietnameseDialog.getByLabel('Lương tháng')).toHaveValue('240000')
    const request = page.waitForRequest(r => r.url().endsWith('/payroll-codes') && r.method() === 'POST')
    await vietnameseDialog.getByRole('button', { name: 'Lưu', exact: true }).click()
    const payload = (await request).postDataJSON()
    expect(payload.code).toBe('FT-NAIL')
    expect(payload.rate).toMatchObject({ monthlyAmount: '240000', hourlyAmount: null, currency: 'JPY' })
    await expect(page.getByRole('rowheader', { name: 'FT-NAIL' })).toBeVisible()
    await page.getByLabel('Tìm theo mã hoặc mô tả').fill('does not match')
    await page.getByRole('button', { name: 'Tìm kiếm', exact: true }).click()
    await expect(page.getByText('Không tìm thấy mã lương phù hợp.')).toBeVisible()
    await page.getByRole('button', { name: 'Xóa bộ lọc' }).click()
    await expect(page.getByRole('rowheader', { name: 'FT-NAIL' })).toBeVisible()
})

test('duplicate response highlights Code and keeps the draft', async ({ page }) => {
    await workspace(page, grants, ['payroll'])
    await page.route(payrollCodesPath, route =>
        route.request().method() === 'GET'
            ? ok(route, [])
            : route.fulfill({
                  status: 409,
                  json: {
                      success: false,
                      error: {
                          code: 'payroll_codes.duplicate_code',
                          fieldErrors: { code: ['payroll_codes.duplicate_code'] },
                      },
                  },
              })
    )
    await page.goto('/#payroll-codes')
    await page.getByRole('button', { name: 'Create payroll code', exact: true }).click()
    const dialog = await fillCode(page)
    await dialog.getByRole('button', { name: 'Save', exact: true }).click()
    await expect(dialog.getByLabel('Code', { exact: true })).toHaveAttribute('aria-invalid', 'true')
    await expect(dialog.getByLabel('Code', { exact: true })).toHaveValue('FT-NAIL')
    await expect(dialog.getByLabel('Monthly base')).toHaveValue('240000')
})

test('rate revisions keep history visible after retirement', async ({ page }) => {
    await workspace(page, grants, ['payroll'])
    let current = code
    const rates = [firstRate]
    await page.route(payrollCodesPath, route => ok(route, [current]))
    await page.route(payrollCodesPath + '/code-id/revisions', route => {
        if (route.request().method() === 'GET') return ok(route, rates)
        const input = route.request().postDataJSON()
        const latestRate = { ...input.rate, id: 'rate-2' }
        rates.unshift(latestRate)
        current = { ...current, latestRate, version: 2 }
        return ok(route, current)
    })
    await page.route(payrollCodesPath + '/code-id/retire', route => {
        current = { ...current, isActive: false, version: 3 }
        return ok(route, current)
    })
    await page.goto('/#payroll-codes')
    await page.getByRole('button', { name: 'Add rate revision' }).click()
    const editor = page.getByRole('dialog', { name: 'Add rate revision' })
    await editor.getByLabel('Effective from').fill('2027-02-01')
    await editor.getByLabel('Monthly base').fill('250000')
    await editor.getByRole('button', { name: 'Save', exact: true }).click()
    await expect(page.getByText('250000 JPY')).toBeVisible()
    await page.getByRole('button', { name: 'Retire code', exact: true }).click()
    await page.getByRole('dialog', { name: 'Retire code' }).getByRole('button', { name: 'Retire code' }).click()
    await expect(page.getByText('Retired', { exact: true })).toBeVisible()
    await page.getByRole('button', { name: 'Rate history', exact: true }).click()
    const history = page.getByRole('dialog', { name: 'Rate history' })
    await expect(history.getByText('240000 JPY')).toBeVisible()
    await expect(history.getByText('250000 JPY')).toBeVisible()
})

for (const scenario of [
    {
        permissions: ['catalogs.view', 'payroll.view_organization'],
        features: ['payroll'],
        name: 'management grant is missing',
    },
    { permissions: grants, features: ['catalogs'], name: 'payroll is disabled' },
]) {
    test('blocks catalog reads when ' + scenario.name, async ({ page }) => {
        await workspace(page, scenario.permissions, scenario.features)
        let reads = 0
        await page.route(payrollCodesPath + '*', route => {
            reads++
            return ok(route, [])
        })
        await page.goto('/#payroll-codes')
        await expect(page.getByRole('heading', { name: 'Overview' })).toBeVisible()
        await expect(page.getByRole('link', { name: 'Payroll codes' })).toHaveCount(0)
        expect(reads).toBe(0)
    })
}

test('a stale rate edit stays in the modal until reloaded', async ({ page }) => {
    await workspace(page, grants, ['payroll'])
    await page.route(payrollCodesPath, route => ok(route, [code]))
    await page.route(payrollCodesPath + '/code-id/revisions', route =>
        route.fulfill({ status: 409, json: { success: false, error: { code: 'payroll_codes.stale_version' } } })
    )
    await page.goto('/#payroll-codes')
    await page.getByRole('button', { name: 'Add rate revision' }).click()
    const editor = page.getByRole('dialog', { name: 'Add rate revision' })
    await editor.getByLabel('Effective from').fill('2027-02-01')
    await editor.getByLabel('Monthly base').fill('255000')
    await editor.getByRole('button', { name: 'Save', exact: true }).click()
    await expect(editor.getByText('This payroll code has changed. Reload before saving.')).toBeVisible()
    await expect(editor.getByLabel('Monthly base')).toHaveValue('255000')
    await expect(editor.getByRole('button', { name: 'Save', exact: true })).toBeDisabled()
})

test('organization switch discards an old payroll response, search and editor on mobile', async ({ page }) => {
    await page.setViewportSize({ width: 360, height: 760 })
    await workspace(page, grants, ['payroll'])
    await page.route('**/api/auth/session', route =>
        ok(route, {
            accountId: 'actor',
            email: 'admin@example.com',
            expiresAt: new Date(Date.now() + 3600000).toISOString(),
            organizations: [
                { id: 'first', name: 'First salon', memberId: 'first-member' },
                { id: 'second', name: 'Second salon', memberId: 'second-member' },
            ],
        })
    )
    let signalStarted: () => void = () => {}
    let releaseRead: () => void = () => {}
    const started = new Promise<void>(resolve => {
        signalStarted = resolve
    })
    const released = new Promise<void>(resolve => {
        releaseRead = resolve
    })
    await page.route('**/api/v1/organizations/first/payroll-codes*', async route => {
        if (route.request().url().includes('?search=')) {
            signalStarted()
            await released
        }
        await ok(route, [{ ...code, code: 'FIRST-A' }]).catch(() => {})
    })
    await page.route('**/api/v1/organizations/second/payroll-codes*', route =>
        ok(route, [{ ...code, code: 'SECOND-B' }])
    )
    await page.goto('/')
    const chooseWorkspace = async (name: string) => {
        await page.getByRole('combobox', { name: 'Organization', exact: true }).click()
        await page.getByRole('option', { name, exact: true }).click()
    }
    await chooseWorkspace('First salon')
    await page.getByRole('button', { name: 'Menu', exact: true }).click()
    await page.getByRole('link', { name: 'Payroll codes' }).click()
    await expect(page.getByRole('rowheader', { name: 'FIRST-A' })).toBeVisible()
    await page.getByRole('button', { name: 'Edit description' }).click()
    const editor = page.getByRole('dialog', { name: 'Edit description' })
    await expect(editor).toBeVisible()
    await page.keyboard.press('Escape')
    const search = page.getByLabel('Search by code or description')
    await search.fill('first')
    await page.getByRole('button', { name: 'Search', exact: true }).click()
    await started
    await chooseWorkspace('Second salon')
    await expect(page.getByRole('rowheader', { name: 'SECOND-B' })).toBeVisible()
    releaseRead()
    await expect(search).toHaveValue('')
    await expect(page.getByText('FIRST-A')).toHaveCount(0)
    expect(await page.locator('.app-shell__body').evaluate(el => el.scrollWidth)).toBeLessThanOrEqual(360)
})
