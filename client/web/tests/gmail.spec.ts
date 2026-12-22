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
    await page.getByRole('link', { name: 'Gmail connections' }).click()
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
