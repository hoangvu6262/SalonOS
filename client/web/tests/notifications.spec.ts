import { expect, test } from '@playwright/test'
import { chooseOption, ok, workspace } from './workspace'

test('bell marks notifications read and resets on branch change', async ({ page }) => {
    await workspace(page, ['notifications.read'], ['notifications'])
    let readAt: string | null = null
    await page.route('**/hubs/notifications/**', route => route.abort())
    await page.route('**/organizations/*/notifications**', route => {
        const url = new URL(route.request().url())
        if (url.pathname.endsWith('/read-all')) {
            readAt = new Date().toISOString()
            return ok(route, true)
        }
        if (url.searchParams.get('branchId') === 'B') return ok(route, { unreadCount: 0, items: [] })
        return ok(route, {
            unreadCount: readAt ? 0 : 1,
            items: [{ id: 'candidate', eventType: 'booking_candidate', createdAt: '2026-12-22T00:00:00Z', readAt }],
        })
    })
    await page.goto('/')
    await page.getByRole('button', { name: 'Notifications (1 Unread)' }).click()
    await expect(page.getByText('New booking email processed')).toBeVisible()
    await page.getByRole('button', { name: 'Mark all as read' }).click()
    await expect(page.getByRole('button', { name: 'Mark all as read' })).toBeDisabled()
    await page.keyboard.press('Escape')
    await expect(page.getByRole('button', { name: 'Notifications', exact: true })).toBeVisible()
    await chooseOption(page, 'Branch', 'Branch B')
    await page.getByRole('button', { name: 'Notifications', exact: true }).click()
    await expect(page.getByText('No notifications')).toBeVisible()
})

test('bell is hidden without notification permission', async ({ page }) => {
    await workspace(page, [], ['notifications'])
    await page.goto('/')
    await expect(page.getByRole('heading', { name: 'Overview' })).toBeVisible()
    await expect(page.getByRole('button', { name: 'Notifications' })).toHaveCount(0)
})

test('SignalR invalidation refreshes the unread badge without opening the bell', async ({ page }) => {
    await workspace(page, ['notifications.read'], ['notifications'])
    let unread = 0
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
            if (typeof message === 'string' && message.includes('"protocol":"json"')) {
                socket.send('{}\x1e')
                sendChanged = () => socket.send('{"type":1,"target":"NotificationsChanged","arguments":[]}\x1e')
            }
        })
    })
    await page.route('**/organizations/*/notifications**', route => ok(route, { unreadCount: unread, items: [] }))
    await page.goto('/')
    await expect(page.getByRole('button', { name: 'Notifications', exact: true })).toBeVisible()
    await expect.poll(() => !!sendChanged).toBe(true)
    unread = 1
    sendChanged?.()
    await expect(page.getByRole('button', { name: 'Notifications (1 Unread)' })).toBeVisible()
})
