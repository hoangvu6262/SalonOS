import { expect, test, type Page } from '@playwright/test'
import { chooseOption, ok, workspace } from './workspace'

const allAppointmentFeatures = ['appointments_tasks', 'customers', 'services', 'availability', 'employees']

const managerPermissions = [
    'appointments_tasks.view_branch',
    'appointments_tasks.create',
    'appointments_tasks.edit',
    'appointments_tasks.assign',
    'appointments_tasks.confirm',
    'appointments_tasks.cancel',
    'customers.view',
    'customers.add',
    'services.view',
]

function todayTokyo() {
    return new Intl.DateTimeFormat('sv-SE', {
        year: 'numeric',
        month: '2-digit',
        day: '2-digit',
        timeZone: 'Asia/Tokyo',
    }).format(new Date())
}

function nextIsoDay(iso: string) {
    const [y, m, d] = iso.split('-').map(Number)
    const next = new Date(Date.UTC(y, m - 1, d + 1))
    return next.toISOString().slice(0, 10)
}

async function setupTokyoBranch(page: Page, permissions: string[]) {
    await workspace(page, permissions, allAppointmentFeatures)
    await page.route('**/api/v1/organizations/*/my-branches', r =>
        ok(r, [
            { id: 'A', name: 'Tokyo Flagship', timeZone: 'Asia/Tokyo' },
            { id: 'B', name: 'Osaka Studio', timeZone: 'Asia/Tokyo' },
        ])
    )
    await page.route('**/api/v1/organizations/*/services*', r =>
        ok(r, {
            items: [
                {
                    id: 'svc-1',
                    code: 'GEL',
                    name: 'Gel Nail',
                    defaultMinutes: 60,
                    isActive: true,
                    version: 1,
                    offering: { enabled: true, durationMinutes: 60, bufferMinutes: 0, employeeIds: ['emp-1'] },
                },
            ],
            organizationBuffer: 0,
            branchBuffer: 0,
            bufferVersion: 1,
        })
    )
    await page.route('**/api/v1/organizations/*/customers/responsible-employees*', r =>
        ok(r, [
            { id: 'emp-1', code: 'E01', fullName: 'Linh' },
            { id: 'emp-2', code: 'E02', fullName: 'Mai' },
        ])
    )
    await page.route('**/api/v1/organizations/*/customers?*', r =>
        ok(r, [
            {
                id: 'cust-1',
                code: '101',
                fullName: 'Aiko Tanaka',
                phone: '09012345678',
                email: 'aiko@example.com',
                acquisitionSourceId: null,
                responsibleEmployees: [],
            },
        ])
    )
}

test('calendar and list show identical bookings in branch time across date boundaries and language switches', async ({
    page,
}) => {
    const today = todayTokyo()
    const tomorrow = nextIsoDay(today)

    const bookings = [
        {
            id: 'apt-1',
            customerId: 'cust-1',
            customerCode: '101',
            customerName: 'Aiko Tanaka',
            employeeId: 'emp-1',
            employeeCode: 'E01',
            employeeName: 'Linh',
            status: 'confirmed',
            startAt: `${today}T01:00:00Z`,
            serviceEndAt: `${today}T02:00:00Z`,
            cleanupEndAt: `${today}T02:00:00Z`,
            localStart: `${today}T10:00`,
            localServiceEnd: `${today}T11:00`,
            localCleanupEnd: `${today}T11:00`,
            durationMinutes: 60,
            cleanupMinutes: 0,
            services: [{ id: 'svc-1', name: 'Gel Nail' }],
            notes: null,
            version: 1,
        },
        {
            id: 'apt-2',
            customerId: 'cust-1',
            customerCode: '101',
            customerName: 'Yuki Sato',
            employeeId: null,
            employeeCode: null,
            employeeName: null,
            status: 'pending_assignment',
            startAt: `${today}T14:30:00Z`,
            serviceEndAt: `${today}T15:30:00Z`,
            cleanupEndAt: `${today}T15:30:00Z`,
            localStart: `${today}T23:30`,
            localServiceEnd: `${tomorrow}T00:30`,
            localCleanupEnd: `${tomorrow}T00:30`,
            durationMinutes: 60,
            cleanupMinutes: 0,
            services: [{ id: 'svc-1', name: 'Gel Nail' }],
            notes: null,
            version: 1,
        },
    ]

    await setupTokyoBranch(page, managerPermissions)
    await page.route('**/appointments/calendar?*', r => ok(r, { items: bookings, branchTimeZone: 'Asia/Tokyo' }))
    await page.route('**/appointments/unassigned*', r => ok(r, [bookings[1]]))
    await page.route('**/appointments?*', r =>
        ok(r, { items: bookings, page: 1, pageSize: 20, totalCount: 2, branchTimeZone: 'Asia/Tokyo' })
    )

    await page.goto('/#overview')
    await chooseOption(page, 'Branch', 'Tokyo Flagship')
    await page.getByRole('link', { name: 'Appointments' }).click()

    await expect(page.getByText('Branch time: Asia/Tokyo')).toBeVisible()
    // Pending booking appears immediately on the calendar alongside confirmed booking
    await expect(page.locator('.fc-event', { hasText: 'Aiko Tanaka' })).toBeVisible()
    await expect(page.locator('.fc-event', { hasText: 'Yuki Sato' })).toBeVisible()

    // Switch to List view — same bookings and midnight-crossing branch time shown
    await page.getByRole('button', { name: 'List', exact: true }).click()
    await expect(page.getByRole('table', { name: 'Branch appointments' })).toBeVisible()
    await expect(page.getByRole('cell', { name: /Aiko Tanaka/ })).toBeVisible()
    await expect(page.getByRole('cell', { name: /Yuki Sato/ })).toBeVisible()
    await expect(page.getByRole('rowheader', { name: /23:30.*00:30/ })).toBeVisible()

    // Switch language to Vietnamese and verify labels update while keeping List view and bookings
    await page.getByRole('button', { name: 'Tiếng Việt' }).click()
    await expect(page.getByRole('heading', { name: 'Lịch hẹn' })).toBeVisible()
    await expect(page.getByText('Giờ chi nhánh: Asia/Tokyo')).toBeVisible()
    await expect(page.getByRole('cell', { name: /Yuki Sato/ })).toBeVisible()
    await expect(page.getByText('Chờ phân công').first()).toBeVisible()
})

test('unassigned queue requires explicit employee choice even when only one qualifies and shows unavailable reasons', async ({
    page,
}) => {
    const today = todayTokyo()
    const unassignedBooking = {
        id: 'apt-unassigned',
        customerId: 'cust-1',
        customerCode: '101',
        customerName: 'Aiko Tanaka',
        employeeId: null,
        employeeCode: null,
        employeeName: null,
        status: 'pending_assignment',
        startAt: `${today}T01:00:00Z`,
        serviceEndAt: `${today}T02:00:00Z`,
        cleanupEndAt: `${today}T02:00:00Z`,
        localStart: `${today}T10:00`,
        localServiceEnd: `${today}T11:00`,
        localCleanupEnd: `${today}T11:00`,
        durationMinutes: 60,
        cleanupMinutes: 0,
        services: [{ id: 'svc-1', name: 'Gel Nail' }],
        notes: 'VIP guest',
        version: 2,
    }

    let assignPayload: unknown = null

    await setupTokyoBranch(page, managerPermissions)
    await page.route('**/appointments/calendar?*', r =>
        ok(r, { items: [unassignedBooking], branchTimeZone: 'Asia/Tokyo' })
    )
    await page.route('**/appointments/unassigned*', r => ok(r, [unassignedBooking]))
    await page.route('**/appointments?*', r =>
        ok(r, { items: [unassignedBooking], page: 1, pageSize: 20, totalCount: 1, branchTimeZone: 'Asia/Tokyo' })
    )
    await page.route('**/appointments/apt-unassigned', r =>
        ok(r, {
            ...unassignedBooking,
            organizationId: 'salon',
            branchId: 'A',
            requestId: 'req-1',
            createdByMemberId: 'member',
            createdAt: `${today}T00:00:00Z`,
            updatedAt: `${today}T00:00:00Z`,
            serviceIds: ['svc-1'],
            history: [],
            branchTimeZone: 'Asia/Tokyo',
        })
    )
    await page.route('**/appointments/check', r =>
        ok(r, {
            eligibleEmployees: [{ id: 'emp-1', code: 'E01', fullName: 'Linh' }],
            hasUnassignedPlace: true,
            window: {
                startUtc: `${today}T01:00:00Z`,
                serviceEndUtc: `${today}T02:00:00Z`,
                cleanupEndUtc: `${today}T02:00:00Z`,
            },
            unavailableEmployees: [
                { id: 'emp-2', code: 'E02', fullName: 'Mai', reason: 'slot_conflict' },
                { id: 'emp-3', code: 'E03', fullName: 'An', reason: 'not_qualified' },
            ],
        })
    )
    await page.route('**/appointments/apt-unassigned/assign', r => {
        assignPayload = r.request().postDataJSON()
        return ok(r, {
            ...unassignedBooking,
            organizationId: 'salon',
            branchId: 'A',
            employeeId: 'emp-1',
            employeeCode: 'E01',
            employeeName: 'Linh',
            status: 'pending_confirmation',
            version: 3,
            requestId: 'req-1',
            createdByMemberId: 'member',
            createdAt: `${today}T00:00:00Z`,
            updatedAt: `${today}T00:05:00Z`,
            serviceIds: ['svc-1'],
            history: [],
            branchTimeZone: 'Asia/Tokyo',
        })
    })

    await page.goto('/#overview')
    await chooseOption(page, 'Branch', 'Tokyo Flagship')
    await page.getByRole('link', { name: 'Appointments' }).click()

    const queue = page.getByLabel('Unassigned queue')
    await expect(queue).toBeVisible()
    await queue.getByRole('button', { name: 'Assign' }).click()

    const dialog = page.getByRole('dialog')
    await expect(dialog).toBeVisible()
    // Single eligible employee is NOT auto-selected; button stays disabled until explicitly chosen
    await expect(dialog.getByText(/Only one employee qualifies/)).toBeVisible()
    await expect(dialog.getByRole('button', { name: 'Assign employee' })).toBeDisabled()
    // Unavailable staff reasons are displayed clearly
    await expect(dialog.getByText('Overlaps another appointment')).toBeVisible()
    await expect(dialog.getByText('Not qualified for selected services')).toBeVisible()

    // Manager explicitly chooses the sole eligible employee
    await dialog.getByLabel('Linh (E01)').check()
    await expect(dialog.getByRole('button', { name: 'Assign employee' })).toBeEnabled()
    await dialog.getByRole('button', { name: 'Assign employee' }).click()

    await expect.poll(() => assignPayload).toEqual({ expectedVersion: 2, employeeId: 'emp-1', confirm: false })
})

test('read-only user cannot move events or mutate appointments', async ({ page }) => {
    const today = todayTokyo()
    const booking = {
        id: 'apt-ro',
        customerId: 'cust-1',
        customerCode: '101',
        customerName: 'Aiko Tanaka',
        employeeId: 'emp-1',
        employeeCode: 'E01',
        employeeName: 'Linh',
        status: 'confirmed',
        startAt: `${today}T01:00:00Z`,
        serviceEndAt: `${today}T02:00:00Z`,
        cleanupEndAt: `${today}T02:00:00Z`,
        localStart: `${today}T10:00`,
        localServiceEnd: `${today}T11:00`,
        localCleanupEnd: `${today}T11:00`,
        durationMinutes: 60,
        cleanupMinutes: 0,
        services: [{ id: 'svc-1', name: 'Gel Nail' }],
        notes: null,
        version: 1,
    }

    await setupTokyoBranch(page, ['appointments_tasks.view_branch'])
    await page.route('**/appointments/calendar?*', r => ok(r, { items: [booking], branchTimeZone: 'Asia/Tokyo' }))
    await page.route('**/appointments/unassigned*', r => ok(r, []))
    await page.route('**/appointments?*', r =>
        ok(r, { items: [booking], page: 1, pageSize: 20, totalCount: 1, branchTimeZone: 'Asia/Tokyo' })
    )
    await page.route('**/appointments/apt-ro', r =>
        ok(r, {
            ...booking,
            organizationId: 'salon',
            branchId: 'A',
            requestId: 'req-1',
            createdByMemberId: 'member',
            createdAt: `${today}T00:00:00Z`,
            updatedAt: `${today}T00:00:00Z`,
            serviceIds: ['svc-1'],
            history: [],
            branchTimeZone: 'Asia/Tokyo',
        })
    )

    await page.goto('/#overview')
    await chooseOption(page, 'Branch', 'Tokyo Flagship')
    await page.getByRole('link', { name: 'Appointments' }).click()

    await expect(page.locator('.appointments-calendar')).toHaveAttribute('data-readonly', 'true')
    await expect(page.getByRole('button', { name: 'New appointment' })).toHaveCount(0)

    await page.locator('.fc-event', { hasText: 'Aiko Tanaka' }).click()
    const dialog = page.getByRole('dialog')
    await expect(dialog.getByText(/Read-only access/)).toBeVisible()
    await expect(dialog.getByRole('tab', { name: 'Reschedule' })).toHaveCount(0)
    await expect(dialog.getByRole('tab', { name: 'Assign employee' })).toHaveCount(0)
    await expect(dialog.getByRole('tab', { name: 'Cancel' })).toHaveCount(0)
})

test('failed drag reverts the event to its original slot and displays the server error', async ({ page }) => {
    const today = todayTokyo()
    const booking = {
        id: 'apt-drag',
        customerId: 'cust-1',
        customerCode: '101',
        customerName: 'Aiko Tanaka',
        employeeId: 'emp-1',
        employeeCode: 'E01',
        employeeName: 'Linh',
        status: 'confirmed',
        startAt: `${today}T01:00:00Z`,
        serviceEndAt: `${today}T02:00:00Z`,
        cleanupEndAt: `${today}T02:00:00Z`,
        localStart: `${today}T10:00`,
        localServiceEnd: `${today}T11:00`,
        localCleanupEnd: `${today}T11:00`,
        durationMinutes: 60,
        cleanupMinutes: 0,
        services: [{ id: 'svc-1', name: 'Gel Nail' }],
        notes: null,
        version: 1,
    }

    let moveCalled = false
    await setupTokyoBranch(page, managerPermissions)
    await page.route('**/appointments/calendar?*', r => ok(r, { items: [booking], branchTimeZone: 'Asia/Tokyo' }))
    await page.route('**/appointments/unassigned*', r => ok(r, []))
    await page.route('**/appointments?*', r =>
        ok(r, { items: [booking], page: 1, pageSize: 20, totalCount: 1, branchTimeZone: 'Asia/Tokyo' })
    )
    await page.route('**/appointments/apt-drag/move', r => {
        moveCalled = true
        return r.fulfill({
            status: 409,
            json: {
                success: false,
                error: { code: 'appointments.slot_unavailable', message: 'Overlapping booking', traceId: 'trace-1' },
            },
        })
    })

    await page.goto('/#overview')
    await chooseOption(page, 'Branch', 'Tokyo Flagship')
    await page.getByRole('link', { name: 'Appointments' }).click()

    const event = page.locator('.fc-event', { hasText: 'Aiko Tanaka' }).first()
    await expect(event).toBeVisible()
    await event.scrollIntoViewIfNeeded()
    const beforeBox = await event.boundingBox()
    expect(beforeBox).not.toBeNull()

    // Drag upward by 2 hours (10:00 -> 08:00, safely inside the visible viewport)
    await page.mouse.move(beforeBox!.x + beforeBox!.width / 2, beforeBox!.y + beforeBox!.height / 2)
    await page.mouse.down()
    await page.mouse.move(beforeBox!.x + beforeBox!.width / 2, beforeBox!.y + beforeBox!.height / 2 - 96, { steps: 12 })
    await page.mouse.up()

    await expect.poll(() => moveCalled).toBe(true)
    await expect(page.getByText('That employee already has an overlapping booking.')).toBeVisible()

    // Original event position is restored
    const afterBox = await event.boundingBox()
    expect(afterBox).not.toBeNull()
    expect(Math.abs(afterBox!.y - beforeBox!.y)).toBeLessThan(4)
})

test('calendar keeps its filters and time grid within the workspace', async ({ page }) => {
    await setupTokyoBranch(page, managerPermissions)
    await page.route('**/appointments/calendar?*', r => ok(r, { items: [], branchTimeZone: 'Asia/Tokyo' }))
    await page.route('**/appointments/unassigned*', r => ok(r, []))
    await page.goto('/#overview')
    await chooseOption(page, 'Branch', 'Tokyo Flagship')
    await page.getByRole('link', { name: 'Appointments' }).click()
    const filters = page.getByRole('button', { name: 'Filters', exact: true })
    await filters.click()
    await expect(page.getByText('From date', { exact: true })).toBeVisible()
    await page.keyboard.press('Escape')
    for (const width of [1440, 390]) {
        await page.setViewportSize({ width, height: 740 })
        const body = page.locator('.app-shell__body')
        await expect(page.locator('.appointments-calendar .fc-timegrid-body')).toBeVisible()
        await expect.poll(() => body.evaluate(el => el.scrollHeight - el.clientHeight)).toBeLessThanOrEqual(1)
        await expect(filters).toBeInViewport()
        await expect
            .poll(() =>
                page
                    .locator('.appointments-calendar .fc-scroller')
                    .evaluateAll(nodes => nodes.some(el => el.scrollHeight > el.clientHeight && el.clientHeight > 100))
            )
            .toBe(true)
    }
})
