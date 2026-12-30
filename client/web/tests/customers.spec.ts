import { expect, test } from '@playwright/test'
import { workspace, ok, chooseOption } from './workspace'

const customer = {
    id: 'one',
    code: '1',
    fullName: 'Alex',
    phone: '090',
    email: null,
    responsibleEmployees: [],
    acquisitionSourceId: null,
}

for (const outcome of ['none', 'existing', 'conflict']) {
    test('customer creation handles ' + outcome, async ({ page }) => {
        await workspace(page, ['customers.view', 'customers.add'], ['customers'])
        let saves = 0
        await page.route('**/organizations/*/customers**', r => {
            const url = new URL(r.request().url())
            expect(url.searchParams.get('branchId')).toBe('A')
            if (url.pathname.endsWith('/match'))
                return ok(r, { outcome, matches: outcome === 'none' ? [] : [customer] })
            if (r.request().method() === 'POST') {
                saves++
                return ok(r, { id: 'one' })
            }
            return ok(r, saves ? [customer] : [])
        })
        await page.goto('/')
        await chooseOption(page, 'Branch', 'Branch A')
        await page.getByRole('link', { name: 'Customers', exact: true }).click()
        await page.getByRole('button', { name: 'Add customer' }).click()
        const dialog = page.getByRole('dialog')
        await dialog.getByLabel('Full name').fill('Alex')
        await dialog.getByRole('button', { name: 'Save' }).click()
        await expect(dialog.getByText('Enter a phone number or email.')).toBeVisible()
        await dialog.getByLabel('Phone').fill('090')
        await dialog.getByRole('button', { name: 'Save' }).click()
        if (outcome === 'none') await expect(page.getByRole('table').getByText('Alex')).toBeVisible()
        else
            await expect(
                dialog.getByText(outcome === 'existing' ? 'Existing customer' : 'Review conflicting contacts')
            ).toBeVisible()
        expect(saves).toBe(outcome === 'none' ? 1 : 0)
    })
}
test('view-only users lose previous results on branch change', async ({ page }) => {
    await workspace(page, ['customers.view'], ['customers'])
    await page.route('**/organizations/*/customers**', r =>
        ok(r, r.request().url().includes('branchId=A') ? [customer] : [])
    )
    await page.goto('/')
    await chooseOption(page, 'Branch', 'Branch A')
    await page.getByRole('link', { name: 'Customers', exact: true }).click()
    await expect(page.getByText('Alex')).toBeVisible()
    await expect(page.getByRole('button', { name: 'Add customer' })).toHaveCount(0)
    await chooseOption(page, 'Branch', 'Branch B')
    await expect(page.getByRole('status').filter({ hasText: 'No customers at this branch yet.' })).toBeVisible()
    await page.getByRole('searchbox').fill('Alex')
    await page.getByRole('button', { name: 'Search', exact: true }).click()
    await expect(page.getByText('No customers found.')).toBeVisible()
    await expect(page.getByText('Alex')).toHaveCount(0)
})

test('add-only access uses Vietnamese copy and never reads customer profiles', async ({ page }) => {
    await workspace(page, ['customers.add'], ['customers'])
    const calls: string[] = []
    await page.route('**/organizations/*/customers**', r => {
        calls.push(r.request().method())
        return r.fulfill({ status: 409, json: { success: false, error: { code: 'customers.conflict' } } })
    })
    await page.goto('/')
    await chooseOption(page, 'Branch', 'Branch A')
    await page.getByRole('link', { name: 'Customers', exact: true }).click()
    await page.getByRole('button', { name: 'Tiếng Việt' }).click()
    await page.getByRole('button', { name: 'Thêm khách hàng' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByLabel('Họ tên').fill('An')
    await dialog.getByLabel('Email').fill('an@example.org')
    await dialog.getByRole('button', { name: 'Lưu' }).click()
    await expect(dialog.getByText('Cần kiểm tra thông tin liên hệ.')).toBeVisible()
    expect(calls).toEqual(['POST'])
})

test('searches a single source and multiple employees and submits their IDs', async ({ page }) => {
    await workspace(page, ['customers.add', 'catalogs.view'], ['customers', 'catalogs', 'employees'])
    await page.route('**/customer-sources?*', r => ok(r, [{ id: 'source', name: 'Referral' }]))
    await page.route('**/customers/responsible-employees?*', r =>
        ok(r, [
            { id: 'first', fullName: 'An', code: 'E01' },
            { id: 'second', fullName: 'An', code: 'E02' },
        ])
    )
    let payload
    await page.route('**/customers?*', r => {
        payload = r.request().postDataJSON()
        return ok(r, { id: 'created' })
    })
    await page.goto('/')
    await chooseOption(page, 'Branch', 'Branch A')
    await page.getByRole('link', { name: 'Customers', exact: true }).click()
    await page.getByRole('button', { name: 'Add customer' }).click()
    const form = page.getByRole('dialog')
    await form.getByLabel('Full name').fill('Alex')
    await form.getByLabel('Phone').fill('090')
    await form.getByRole('combobox', { name: 'Customer source' }).fill('ref')
    await page.getByRole('option', { name: 'Referral' }).click()
    const staff = form.getByRole('combobox', { name: 'Responsible employees' })
    for (const code of ['E02', 'E01']) {
        await staff.fill(code)
        await page.getByRole('option', { name: 'An · ' + code }).click()
    }
    await staff.press('Escape')
    await form.getByRole('button', { name: 'Save' }).click()
    await expect(form).toHaveCount(0)
    expect(payload).toMatchObject({ acquisitionSourceId: 'source', responsibleEmployeeIds: ['second', 'first'] })
})

test('customer search runs after typing and clears without another submit', async ({ page }) => {
    await workspace(page, ['customers.view'], ['customers'])
    await page.route('**/organizations/*/customers?*', r =>
        ok(r, new URL(r.request().url()).searchParams.get('search') === 'Alex' ? [customer] : [])
    )
    await page.goto('/')
    await chooseOption(page, 'Branch', 'Branch A')
    await page.getByRole('link', { name: 'Customers', exact: true }).click()
    await page.getByRole('searchbox').fill('  Alex ')
    await expect(page.getByRole('rowheader', { name: 'Alex' })).toBeVisible()
    await page.getByRole('searchbox').clear()
    await expect(page.getByText('No customers at this branch yet.')).toBeVisible()
})
