import { expect, test } from '@playwright/test'
import { workspace, ok, chooseOption } from './workspace'

const root = '**/organizations/*/gmail-connections'
const grant = 'gmail.configure_connections'
const inbox = {
    id: 'inbox',
    version: 1,
    email: 'demo@example.org',
    branchId: null,
    status: 'Active',
    busy: false,
    lastSuccess: null,
    failure: null,
}

test('booking viewers can filter and inspect parsed emails without connection or routing actions', async ({ page }) => {
    await workspace(page, ['gmail.view_bookings'], ['gmail'])
    await page.route(root + '/booking-inboxes**', r => ok(r, [{ id: inbox.id, email: inbox.email, branchId: null }]))
    const booking = {
        id: 'first',
        reference: 'ABC-123',
        status: 'Parsed',
        provider: 'SALON BOARD',
        service: 'Nail art',
        localStart: '2027-01-05T13:00:00',
        processedAt: '2027-01-04T09:00:00Z',
        durationMinutes: 60,
        points: 0,
        quoted: 5000,
        expected: 5000,
        branch: 'Tokyo',
        employee: 'Kim',
        requestedEmployee: 'キム',
    }
    await page.route(root + '/inbox/bookings**', r => {
        const params = new URL(r.request().url()).searchParams
        const review = params.get('status') === 'NeedsReview'
        const second = params.get('page') === '2'
        const item =
            review || second
                ? {
                      ...booking,
                      id: 'second',
                      reference: 'XYZ-111',
                      status: 'NeedsReview',
                      reason: 'unmatched_staff',
                      employee: null,
                  }
                : booking
        const match = item.reference.includes(params.get('search') ?? '')
        const items = match ? [item] : []
        if (review && match)
            items.push({
                ...item,
                id: 'third',
                reference: 'MAP-222',
                status: 'NeedsReview',
                reason: 'unmapped_service',
                employee: null,
            })
        return ok(r, { items, hasMore: !second && !review && match })
    })
    await page.goto('/#gmail')
    await page.getByRole('button', { name: 'Actions for demo@example.org' }).click()
    await expect(page.getByRole('menuitem')).toHaveCount(1)
    await page.getByRole('menuitem', { name: 'Parsed emails' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByRole('button', { name: /ABC-123/ }).click()
    await expect(dialog.getByText('2027-01-05 13:00', { exact: true })).toBeVisible()
    await expect(dialog.getByText('Kim', { exact: true })).toBeVisible()
    await expect(dialog.getByText('0', { exact: true })).toBeVisible()
    await dialog.getByRole('button', { name: 'Next' }).click()
    await expect(dialog.getByText('XYZ-111')).toBeVisible()
    await chooseOption(page, 'Status', 'Review')
    await expect(dialog.getByRole('button', { name: 'Previous' })).toBeDisabled()
    await dialog.getByRole('button', { name: /XYZ-111/ }).click()
    await expect(dialog.getByText('No eligible employee matches the staff name.')).toBeVisible()
    await dialog.getByRole('button', { name: /MAP-222/ }).click()
    await expect(page.getByText('Map the service name for this branch.')).toBeVisible()
    await dialog.getByLabel('Search by booking reference').fill('ABC')
    await expect(dialog.getByText('No matching booking emails.')).toBeVisible()
    await chooseOption(page, 'Status', 'All')
    await expect(dialog.getByText('ABC-123')).toBeVisible()
})

test('routing only shows the editor without connection actions', async ({ page }) => {
    await workspace(page, ['gmail.manage_routing'], ['gmail'])
    await page.route(root + '/routing**', r =>
        ok(r, [{ id: inbox.id, branchId: null, email: inbox.email, configured: false }])
    )
    await page.route(root + '/inbox/routing**', r =>
        ok(r, {
            edit: { version: 1, sources: [] },
            providers: [{ code: 'sample', name: 'Sample provider', available: true, productionVerified: false }],
            customerSources: [],
            branches: [],
            employees: [],
            canSelectSources: true,
            canSelectEmployees: true,
        })
    )
    await page.goto('/#gmail')
    await expect(page.getByRole('button', { name: 'Connect Gmail' })).toHaveCount(0)
    await page.getByRole('button', { name: 'Actions for demo@example.org' }).click()
    await expect(page.getByRole('menuitem', { name: 'Disable' })).toHaveCount(0)
    await page.getByRole('menuitem', { name: 'Sources & Routing' }).click()
    await expect(page.getByRole('dialog').getByText('Sample provider')).toBeVisible()
    await expect(page.getByText(/No active customer sources/)).toBeVisible()
})

test('routing validates branch evidence and reloads a stale draft in Vietnamese', async ({ page }) => {
    const source = '617e746d-06a6-4946-bb08-d8415e38273a'
    const branch = 'd55fbc3b-5548-4ef8-a369-4799ce789d90'
    const employee = '066b0ac3-a88c-4687-bdf2-9b13e5cfa9d7'
    let reads = 0
    let saves = 0
    await workspace(page, ['gmail.manage_routing'], ['gmail'])
    await page.route(root + '/routing**', r => ok(r, [{ ...inbox, configured: false }]))
    await page.route(root + '/inbox/routing**', r => {
        if (r.request().method() === 'PUT') {
            saves++
            const edit = r.request().postDataJSON()
            expect(edit.version).toBe(saves)
            expect(edit.sources[0]).toMatchObject({
                provider: 'sample',
                customerSourceId: source,
                enabled: true,
                branches: [{ branchId: branch, storeId: '001' }],
                staff: [{ employeeId: employee, alias: 'Test' }],
            })
            return saves === 1 ? r.fulfill({ status: 409, json: { success: false } }) : ok(r, 3)
        }
        if (++reads === 1) return r.fulfill({ status: 503, json: { success: false } })
        return ok(r, {
            edit: { version: reads - 1, sources: [] },
            providers: [{ code: 'sample', name: 'Sample provider', available: true, productionVerified: false }],
            customerSources: [{ id: source, name: 'Customer channel' }],
            branches: [{ id: branch, name: 'Location' }],
            employees: [{ id: employee, name: 'Tester 01' }],
            canSelectSources: true,
            canSelectEmployees: true,
        })
    })
    await page.goto('/#gmail')
    await page.getByRole('button', { name: 'Tiếng Việt' }).click()
    await page.getByRole('button', { name: 'Thao tác với demo@example.org' }).click()
    await page.getByRole('menuitem', { name: 'Nguồn và định tuyến' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByRole('button', { name: 'Thử lại' }).click()
    for (const attempt of [1, 2]) {
        await chooseOption(page, 'Nguồn khách hàng', 'Customer channel')
        await dialog.getByText('Bật nguồn', { exact: true }).click()
        await dialog.getByRole('button', { name: 'Thêm ánh xạ chi nhánh' }).click()
        const save = dialog.getByRole('button', { name: 'Lưu thay đổi' })
        await save.click()
        await expect(dialog.getByText('Nhập mã cửa hàng, tên salon hoặc địa chỉ.')).toBeVisible()
        await dialog.getByLabel('Mã cửa hàng').fill('001')
        await dialog.getByRole('button', { name: 'Thêm bí danh' }).click()
        await chooseOption(page, 'Nhân viên', 'Tester 01')
        await dialog.getByLabel('Tên nhân viên trên thư đặt lịch').fill('Test')
        await save.click()
        if (attempt === 1) {
            await dialog.getByRole('button', { name: 'Tải lại cấu hình' }).click()
            await expect(dialog.getByLabel('Mã cửa hàng')).toHaveCount(0)
        }
    }
    await expect(dialog).toHaveCount(0)
    expect(saves).toBe(2)
})

test('routing grants follow the branch and never expose a shared mailbox', async ({ page }) => {
    await workspace(page, [], ['gmail'])
    await page.route('**/organizations/*/access?branchId=*', r => {
        const branchId = new URL(r.request().url()).searchParams.get('branchId')
        return ok(r, {
            organizationId: 'salon',
            memberId: 'member',
            branchId,
            permissions: branchId === 'A' ? ['gmail.manage_routing'] : [],
            enabledFeatures: ['gmail'],
        })
    })
    await page.route(root + '/routing**', r => {
        expect(new URL(r.request().url()).searchParams.get('branchId')).toBe('A')
        return ok(r, [{ id: inbox.id, branchId: 'A', email: inbox.email, configured: false }])
    })
    await page.goto('/')
    await chooseOption(page, 'Branch', 'Branch A')
    await page.getByRole('button', { name: 'Account', exact: true }).click()
    await page.getByRole('menuitem', { name: 'Gmail connections' }).click()
    await expect(page.getByText(inbox.email)).toBeVisible()
    await expect(page.getByText('Entire organization')).toHaveCount(0)
    await chooseOption(page, 'Branch', 'Branch B')
    await expect(page.getByText(inbox.email)).toHaveCount(0)
    await page.getByRole('button', { name: 'Account', exact: true }).click()
    await expect(page.getByRole('menu')).toBeVisible()
    await expect(page.getByRole('menuitem', { name: 'Gmail connections' })).toHaveCount(0)
    await expect(page.getByRole('menu').getByText('Settings')).toHaveCount(0)
})

test('branch-only consent has no shared scope', async ({ page }) => {
    await workspace(page, [], ['gmail'])
    await page.route('**/organizations/*/access?branchId=*', r =>
        ok(r, {
            organizationId: 'salon',
            memberId: 'member',
            branchId: 'A',
            permissions: [grant],
            enabledFeatures: ['gmail'],
        })
    )
    await page.route(root + '**', r => {
        expect(new URL(r.request().url()).searchParams.get('branchId')).toBe('A')
        return ok(r, [])
    })
    await page.goto('/')
    await chooseOption(page, 'Branch', 'Branch A')
    await page.getByRole('button', { name: 'Account', exact: true }).click()
    await page.getByRole('menuitem', { name: 'Gmail connections' }).click()
    await page.getByRole('button', { name: 'Connect Gmail' }).click()
    const modal = page.getByRole('dialog')
    await expect(modal.getByText('Entire organization')).toHaveCount(0)
    await expect(modal.getByLabel('Start date')).toHaveValue(/^\d{4}-\d{2}-\d{2}$/)
    await expect(modal.getByRole('button', { name: 'Continue with Google' })).toBeEnabled()
})
test('organization can pause and inspect history in Vietnamese', async ({ page }) => {
    await workspace(page, [grant], ['gmail'])
    let status = 'Active'
    await page.route(root + '**', r => {
        const path = new URL(r.request().url()).pathname
        if (path.endsWith('/disable')) {
            status = 'Disabled'
            return ok(r, true)
        }
        if (path.endsWith('/sync-runs')) return ok(r, [])
        return ok(r, [{ ...inbox, status }])
    })
    await page.goto('/#gmail')
    await page.getByRole('button', { name: 'Actions for demo@example.org' }).click()
    await page.getByRole('menuitem', { name: 'Disable' }).click()
    await expect(page.getByText('Disabled', { exact: true })).toBeVisible()
    await page.getByRole('button', { name: 'Tiếng Việt' }).click()
    await page.getByRole('button', { name: 'Thao tác với demo@example.org' }).click()
    await expect(page.getByRole('menuitem', { name: 'Đồng bộ ngay' })).toHaveCount(0)
    await page.getByRole('menuitem', { name: 'Lịch sử đồng bộ' }).click()
    await expect(page.getByText('Chưa có lần đồng bộ nào.')).toBeVisible()
})

test('returns to authorized branch after OAuth and surfaces cancellation', async ({ page }) => {
    await workspace(page, [], ['gmail'])
    await page.addInitScript(() => {
        sessionStorage.setItem('salonos.gmail.organization', 'salon')
        sessionStorage.setItem('salonos.gmail.branch', 'A')
        sessionStorage.setItem('salonos.gmail.result', 'failed')
    })
    await page.route('**/organizations/*/access?branchId=A', r =>
        ok(r, {
            organizationId: 'salon',
            memberId: 'member',
            branchId: 'A',
            permissions: [grant],
            enabledFeatures: ['gmail'],
        })
    )
    await page.route(root + '?branchId=A', r => ok(r, []))
    await page.goto('/#gmail')
    await expect(page.getByText('Google authorization was not completed. Try connecting again.')).toBeVisible()
})

test('gmail list refreshes on SignalR changes without periodic requests', async ({ page }) => {
    await workspace(page, [grant], ['gmail'])
    let reads = 0
    let status = 'Active'
    let sendChanged: (() => void) | undefined
    await page.route('**/hubs/notifications/negotiate**', route =>
        route.fulfill({
            json: {
                negotiateVersion: 1,
                connectionId: 'test',
                connectionToken: 'test',
                availableTransports: [{ transport: 'WebSockets', transferFormats: ['Text', 'Binary'] }],
            },
        })
    )
    await page.routeWebSocket('**/hubs/notifications?**', socket => {
        socket.onMessage(message => {
            if (typeof message !== 'string') return
            for (const frame of message.split('\x1e').filter(Boolean)) {
                const payload = JSON.parse(frame)
                if (payload.protocol === 'json') socket.send('{}\x1e')
                if (payload.target === 'SubscribeGmail') {
                    expect(payload.arguments).toEqual(['salon', null])
                    socket.send(JSON.stringify({ type: 3, invocationId: payload.invocationId }) + '\x1e')
                    sendChanged = () => socket.send('{"type":1,"target":"GmailConnectionsChanged","arguments":[]}\x1e')
                }
            }
        })
    })
    await page.route(root, r => {
        reads++
        return ok(r, [{ ...inbox, status }])
    })
    await page.clock.install()
    await page.goto('/#gmail')
    await expect.poll(() => !!sendChanged).toBe(true)
    await expect(page.getByText('Active', { exact: true })).toBeVisible()
    await expect.poll(() => reads).toBeGreaterThanOrEqual(2)
    const initialReads = reads
    await page.clock.fastForward(16000)
    await page.waitForTimeout(100)
    expect(reads).toBe(initialReads)
    status = 'Disabled'
    sendChanged?.()
    await expect(page.getByText('Disabled', { exact: true })).toBeVisible()
    expect(reads).toBe(initialReads + 1)
})

test('service mapping connects one provider label to two offerings', async ({ page }) => {
    const branch = 'd55fbc3b-5548-4ef8-a369-4799ce789d90'
    const customerSourceId = '617e746d-06a6-4946-bb08-d8415e38273a'
    const ids = ['066b0ac3-a88c-4687-bdf2-9b13e5cfa9d7', '1f7fd32f-4442-43e9-8007-f7ea88ca0966']
    let submitted: unknown
    await workspace(page, ['gmail.manage_routing', 'services.view'], ['gmail', 'services'])
    await page.route(root + '/routing**', r => ok(r, [{ ...inbox, configured: true }]))
    await page.route(root + '/inbox/routing**', r => {
        if (r.request().method() === 'PUT') {
            submitted = r.request().postDataJSON().sources[0].services
            return ok(r, 2)
        }
        return ok(r, {
            edit: {
                version: 1,
                sources: [
                    { provider: 'sample', customerSourceId, enabled: true, branches: [], staff: [], services: [] },
                ],
            },
            providers: [{ code: 'sample', name: 'Provider', available: true, productionVerified: false }],
            customerSources: [{ id: customerSourceId, name: 'Customer channel' }],
            branches: [{ id: branch, name: 'Tokyo' }],
            employees: [],
            canSelectSources: true,
            canSelectEmployees: false,
            canSelectServices: true,
            serviceOptions: {
                [branch]: [
                    { id: ids[0], name: 'Gel Nail' },
                    { id: ids[1], name: 'Nail Art' },
                ],
            },
        })
    })
    await page.goto('/#gmail')
    await page.getByRole('button', { name: 'Actions for demo@example.org' }).click()
    await page.getByRole('menuitem', { name: 'Sources & Routing' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByRole('button', { name: 'Add service mapping' }).click()
    await dialog.getByLabel('Provider service name').fill('Gel + Art')
    await dialog.getByRole('combobox', { name: 'Branch services' }).click()
    for (const name of ['Gel Nail', 'Nail Art']) await page.getByRole('option', { name }).click()
    await page.keyboard.press('Escape')
    await dialog.getByRole('button', { name: 'Save changes' }).click()
    await expect.poll(() => submitted).toEqual([{ branchId: branch, label: 'Gel + Art', serviceIds: ids }])
})
