import { expect, test } from '@playwright/test'
import { chooseOption, ok, workspace } from './workspace'

const payments = '**/api/v1/organizations/*/payment-methods'
const sources = '**/api/v1/organizations/*/customer-sources'
const card = { id: 'c1', name: 'Card', note: '', percentage: '2.5', version: 1, isActive: true }

test('manages payment terms and keeps inactive rows searchable', async ({ page }) => {
    await workspace(page, ['catalogs.manage'], ['catalogs'])
    let item: typeof card | undefined
    const mutations: string[] = []
    await page.route(payments + '**', route => {
        const request = route.request()
        const url = new URL(request.url())
        if (request.method() === 'GET') {
            expect(url.searchParams.get('includeInactive')).toBe('true')
            const search = url.searchParams.get('search') ?? ''
            return ok(route, item && item.name.includes(search) ? [item] : [])
        }
        const data = request.postDataJSON()
        if (item) expect(data.expectedVersion).toBe(item.version)
        else expect(data).toEqual({ name: 'Card', note: '', percentage: '2.5' })
        mutations.push(request.method())
        item = {
            ...card,
            ...item,
            ...data,
            version: (item?.version ?? 0) + 1,
            isActive: !url.pathname.endsWith('/deactivate'),
        }
        return ok(route, item)
    })
    await page.goto('/#catalogs')
    await expect(page.getByText('No payment methods yet.')).toBeVisible()
    await page.getByRole('button', { name: 'Add payment method' }).click()
    const modal = page.getByRole('dialog')
    await expect(modal.getByLabel('Name', { exact: true })).toHaveAttribute('autocomplete', 'off')
    await modal.getByLabel('Name', { exact: true }).fill(' Card ')
    await modal.getByLabel('Percentage').fill('100.0001')
    await modal.getByRole('button', { name: 'Save' }).click()
    await expect(modal.getByLabel('Percentage')).toHaveAttribute('aria-invalid', 'true')
    await modal.getByLabel('Percentage').fill('2.5')
    await modal.getByRole('button', { name: 'Save' }).click()
    await page.getByRole('button', { name: 'Edit', exact: true }).click()
    await modal.getByLabel('Name', { exact: true }).fill('Credit')
    await modal.getByRole('button', { name: 'Save' }).click()
    await expect(page.getByRole('rowheader', { name: 'Credit' })).toBeVisible()
    for (const action of ['Deactivate', 'Reactivate']) {
        await page.getByRole('button', { name: action, exact: true }).click()
        await modal.getByRole('button', { name: action, exact: true }).click()
        await expect(page.getByText(action === 'Deactivate' ? 'Inactive' : 'Active', { exact: true })).toBeVisible()
    }
    expect(mutations).toEqual(['POST', 'PUT', 'POST', 'POST'])
    await page.getByRole('searchbox').fill('no match')
    await page.getByRole('searchbox').press('Enter')
    await expect(page.getByText('No matching entries.')).toBeVisible()
    await page.getByRole('button', { name: 'Clear search' }).click()
    await expect(page.getByRole('rowheader', { name: 'Credit' })).toBeVisible()
})

test('independent fees, exact decimals and bilingual draft', async ({ page }) => {
    await workspace(page, ['catalogs.manage'], ['catalogs'])
    await page.route(payments + '*', r => ok(r, []))
    const writes: unknown[] = []
    await page.route(sources + '*', r => {
        if (r.request().method() === 'POST') writes.push(r.request().postDataJSON())
        return ok(r, [])
    })
    await page.goto('/#catalogs')
    await page.getByRole('tab', { name: 'Customer sources' }).click()
    const modal = page.getByRole('dialog')
    await page.getByRole('button', { name: 'Add customer source' }).click()
    await modal.getByLabel('Name', { exact: true }).fill('App')
    await modal.getByLabel('Fixed fee').fill('2500.125')
    await modal.getByLabel('Percentage').fill('12.5')
    await modal.getByRole('button', { name: 'Save' }).click()
    await expect(modal.getByLabel('Currency')).toHaveAttribute('aria-invalid', 'true')
    await modal.getByLabel('Currency').fill('vnd')
    await page.getByRole('option', { name: /^VND ₫/ }).click()
    await expect(page.getByLabel('Currency', { exact: true })).toHaveValue('VND')
    await expect(page.getByLabel('Fixed fee').locator('..')).toContainText('VND ₫')
    await modal.getByRole('button', { name: 'Tiếng Việt' }).click()
    await expect(modal.getByLabel('Phí cố định')).toHaveValue('2500.125')
    await modal.getByRole('button', { name: 'Lưu' }).click()
    await expect(modal).toHaveCount(0)
    await page.getByRole('button', { name: 'Thêm nguồn khách hàng' }).click()
    await modal.getByLabel('Tên', { exact: true }).fill('Walk-in')
    await modal.getByLabel('Phí cố định').fill('0')
    await expect(modal.getByLabel('Tiền tệ')).toBeDisabled()
    await modal.getByLabel('Tỷ lệ').fill('0')
    await modal.getByRole('button', { name: 'Lưu' }).click()
    await expect(modal).toHaveCount(0)
    expect(writes).toEqual([
        { name: 'App', note: '', fixedFee: '2500.125', percentage: '12.5', currency: 'VND' },
        { name: 'Walk-in', note: '', fixedFee: '0', percentage: '0', currency: null },
    ])
})

test('branch viewer uses the selected branch and loses access on switch', async ({ page }) => {
    await workspace(page)
    await page.route('**/api/v1/organizations/*/access*', r => {
        const branchId = new URL(r.request().url()).searchParams.get('branchId')
        return ok(r, {
            organizationId: 'salon',
            memberId: 'member',
            branchId,
            enabledFeatures: ['catalogs'],
            permissions: branchId === 'A' ? ['catalogs.view', 'catalogs.manage'] : [],
        })
    })
    await page.route(payments + '*', r => {
        expect(new URL(r.request().url()).search).toBe('?branchId=A')
        return ok(r, [card])
    })
    await page.goto('/')
    await chooseOption(page, 'Branch', 'Branch A')
    await page.getByRole('link', { name: 'Catalogs' }).click()
    await expect(page.getByRole('rowheader', { name: 'Card' })).toBeVisible()
    await expect(page.getByRole('button', { name: /Add payment|Edit|Deactivate/ })).toHaveCount(0)
    await chooseOption(page, 'Branch', 'Branch B')
    await expect(page.getByRole('heading', { name: 'Overview' })).toBeVisible()
    await expect(page.getByRole('rowheader')).toHaveCount(0)
})

test('catalog search aligns with its action and empty states fit a narrow screen', async ({ page }) => {
    await workspace(page, ['catalogs.view'], ['catalogs'])
    await page.route(payments + '**', r => ok(r, []))
    await page.route(sources + '**', r => ok(r, []))
    await page.goto('/#catalogs')
    await page.getByRole('button', { name: 'Tiếng Việt' }).click()
    const input = page.getByRole('searchbox', { name: 'Tìm theo tên hoặc ghi chú' })
    const button = page.getByRole('button', { name: 'Tìm kiếm' })
    await expect(input).toBeVisible()
    const fieldBox = (await input.boundingBox())!
    const buttonBox = (await button.boundingBox())!
    expect(Math.abs(fieldBox.y + fieldBox.height / 2 - buttonBox.y - buttonBox.height / 2)).toBeLessThan(3)
    await expect(page.getByText('Chưa có phương thức thanh toán.')).toBeVisible()
    await page.setViewportSize({ width: 320, height: 740 })
    const tabs = page.getByRole('tablist')
    await expect(tabs.getByRole('tab').locator('svg')).toHaveCount(2)
    await expect(tabs.getByRole('tab', { name: 'Phương thức thanh toán' })).toBeInViewport({ ratio: 1 })
    const sourcesTab = tabs.getByRole('tab', { name: 'Nguồn khách hàng' })
    await expect(sourcesTab).toBeInViewport({ ratio: 1 })
    await sourcesTab.click()
    await expect(page.getByText('Chưa có nguồn khách hàng.')).toBeVisible()
    await expect(button).toBeInViewport({ ratio: 1 })
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(320)
})

test('denied direct link makes no business requests', async ({ page }) => {
    await workspace(page, ['catalogs.manage'], [])
    let reads = 0
    await page.route(payments + '*', r => {
        reads++
        return ok(r, [])
    })
    await page.goto('/#catalogs')
    await expect(page).toHaveURL(/#overview$/)
    expect(reads).toBe(0)
})

test('duplicate and stale saves preserve the form, Escape returns focus', async ({ page }) => {
    await workspace(page, ['catalogs.manage'], ['catalogs'])
    let duplicate = true
    await page.route(payments + '**', r => {
        if (r.request().method() === 'GET') return ok(r, [card])
        const error = duplicate
            ? { code: 'catalogs.duplicate_name', fieldErrors: { name: ['catalogs.duplicate_name'] } }
            : { code: 'catalogs.stale_version' }
        duplicate = false
        return r.fulfill({ status: 409, json: { success: false, error } })
    })
    await page.goto('/#catalogs')
    const edit = page.getByRole('button', { name: 'Edit', exact: true })
    await edit.click()
    const modal = page.getByRole('dialog')
    await modal.getByLabel('Name', { exact: true }).fill('New card')
    const save = modal.getByRole('button', { name: 'Save' })
    await save.click()
    await expect(modal.getByLabel('Name', { exact: true })).toHaveAttribute('aria-invalid', 'true')
    await save.click()
    await expect(save).toBeDisabled()
    await expect(modal.getByLabel('Name', { exact: true })).toHaveValue('New card')
    await expect(modal.getByText(/Reload before saving/)).toBeVisible()
    await page.keyboard.press('Escape')
    await expect(edit).toBeFocused()
})

test('switching organizations discards a pending search and ignores late responses', async ({ page }) => {
    await workspace(page, ['catalogs.manage'], ['catalogs'])
    await page.route('**/api/auth/session', route =>
        ok(route, {
            accountId: 'actor',
            email: 'actor@example.com',
            expiresAt: new Date(Date.now() + 3600000).toISOString(),
            organizations: ['First', 'Second'].map(id => ({ id, name: id, memberId: id })),
        })
    )
    let finish!: () => void
    const gate = new Promise<void>(resolve => {
        finish = resolve
    })
    await page.route(payments + '*', async route => {
        const url = new URL(route.request().url())
        if (url.searchParams.has('search')) await gate
        await ok(route, [{ ...card, name: url.pathname.includes('/First/') ? 'Old name' : 'New name' }]).catch(
            () => undefined
        )
    })
    await page.goto('/')
    await chooseOption(page, 'Organization', 'First')
    await page.getByRole('link', { name: 'Catalogs' }).click()
    await expect(page.getByRole('rowheader', { name: 'Old name' })).toBeVisible()
    const search = page.getByRole('searchbox')
    const pending = page.waitForRequest(r => r.url().includes('search=Old'))
    await search.fill('Old')
    await search.press('Enter')
    await pending
    await chooseOption(page, 'Organization', 'Second')
    await expect(page.getByRole('rowheader', { name: 'New name' })).toBeVisible()
    finish()
    await expect(search).toHaveValue('')
    await expect(page.getByText('Old name')).toHaveCount(0)
})

test('direct navigation waits for the single assigned branch', async ({ page }) => {
    await workspace(page)
    await page.route('**/my-branches', r => ok(r, [{ id: 'A', name: 'Main', timeZone: 'UTC' }]))
    await page.route('**/api/v1/organizations/*/access*', r => {
        const branchId = new URL(r.request().url()).searchParams.get('branchId')
        return ok(r, {
            organizationId: 'salon',
            memberId: 'member',
            branchId,
            enabledFeatures: ['catalogs'],
            permissions: branchId ? ['catalogs.view'] : [],
        })
    })
    await page.route(payments + '*', r => ok(r, [card]))
    await page.goto('/#catalogs')
    await expect(page.getByRole('rowheader', { name: 'Card' })).toBeVisible()
    await expect(page).toHaveURL(/#catalogs$/)
})

test('currency options align codes and fit a narrow screen', async ({ page }) => {
    await page.setViewportSize({ width: 360, height: 800 })
    await workspace(page, ['catalogs.manage'], ['catalogs'])
    await page.route(payments + '*', r => ok(r, []))
    await page.route(sources + '*', r => ok(r, []))
    await page.goto('/#catalogs')
    await page.getByRole('tab', { name: 'Customer sources' }).click()
    await page.getByRole('button', { name: 'Add customer source' }).click()
    await page.getByLabel('Fixed fee').fill('1')
    await page.getByLabel('Currency').click()
    const list = page.getByRole('listbox')
    await expect(list).toBeVisible()
    await expect(list.getByRole('option', { name: /^EUR €/ })).toHaveCSS('display', 'grid')
    expect(await list.evaluate(el => el.scrollWidth <= el.clientWidth)).toBe(true)
})
