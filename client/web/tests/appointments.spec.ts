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

async function setupTokyoBranch(page: Page, permissions: string[], features = allAppointmentFeatures) {
    await workspace(page, permissions, features)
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
    // Keep both halves of the overnight appointment inside the displayed week.
    const today = '2026-12-30'
    await page.clock.setFixedTime(new Date(today + 'T03:00:00Z'))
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
    const agenda = page.locator('.daily-agenda')
    await expect(agenda.getByRole('button', { name: /Aiko Tanaka/ })).toBeVisible()
    await agenda.getByRole('button', { name: /Pending assignment 1/ }).click()
    await expect(agenda.getByText('Aiko Tanaka')).toHaveCount(0)
    await expect(agenda.getByText('Yuki Sato')).toBeVisible()
    await page.getByRole('link', { name: 'Appointments' }).click()

    await expect(page.getByText('Branch time: Asia/Tokyo')).toBeVisible()
    // Pending booking appears immediately on the calendar alongside confirmed booking
    await expect(page.locator('.fc-event', { hasText: 'Aiko Tanaka' })).toBeVisible()
    for (const date of [today, tomorrow]) {
        await expect(
            page.locator(`.fc-timegrid-col[data-date="${date}"] .fc-event`, { hasText: 'Yuki Sato' })
        ).toBeVisible()
    }

    const calendar = page.getByRole('tab', { name: 'Calendar', exact: true })
    const list = page.getByRole('tab', { name: 'List', exact: true })
    await expect(calendar).toHaveAttribute('aria-selected', 'true')
    await calendar.focus()
    await page.keyboard.press('ArrowRight')
    await expect(list).toBeFocused()
    await page.keyboard.press('Enter')
    await expect(list).toHaveAttribute('aria-selected', 'true')
    await expect(page.getByRole('table', { name: 'Branch appointments' })).toBeVisible()
    await expect(page.getByRole('cell', { name: /Aiko Tanaka/ })).toBeVisible()
    await expect(page.getByRole('cell', { name: /Yuki Sato/ })).toBeVisible()
    await expect(page.getByRole('rowheader', { name: /23:30.*00:30/ })).toBeVisible()

    // Switch language to Vietnamese and verify labels update while keeping List view and bookings
    await page.getByRole('button', { name: 'Tiếng Việt' }).click()
    await expect(page.getByRole('heading', { name: 'Lịch hẹn' })).toBeVisible()
    await expect(page.getByText('Giờ chi nhánh: Asia/Tokyo')).toBeVisible()
    await expect(page.getByRole('tab', { name: 'Danh sách' })).toHaveAttribute('aria-selected', 'true')
    await expect(page.getByRole('cell', { name: /Yuki Sato/ })).toBeVisible()
    await expect(page.getByText('Chờ phân công').first()).toBeVisible()
})

test('queue opens the shared form and requires an explicit choice from eligible employees only', async ({ page }) => {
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

    await page.locator('.appointments-planner__more summary').click()
    const queue = page.getByLabel('Unassigned queue')
    await expect(queue).toBeVisible()
    await queue.getByRole('button', { name: 'Assign', exact: true }).click()

    const dialog = page.getByRole('dialog')
    await expect(dialog).toBeVisible()
    // Single eligible employee is NOT auto-selected; button stays disabled until explicitly chosen
    await expect(dialog.getByText(/Only one employee qualifies/)).toBeVisible()
    await expect(dialog.getByRole('button', { name: 'Assign employee' })).toBeDisabled()
    await expect(dialog.getByRole('tab')).toHaveCount(3)
    await expect(dialog.getByLabel('Customer', { exact: true })).toHaveValue('Aiko Tanaka (#101)')
    await expect(dialog.getByLabel('Notes')).toHaveValue('VIP guest')
    await expect(
        dialog.getByText(/Unavailable employees|Mai \(E02\)|An \(E03\)|Overlaps another appointment/)
    ).toHaveCount(0)
    await expect(dialog.getByRole('radio')).toHaveCount(1)

    // Manager explicitly chooses the sole eligible employee
    await dialog.getByLabel('Linh (E01)').check()
    await expect(dialog.getByRole('button', { name: 'Assign employee' })).toBeEnabled()
    await dialog.getByRole('button', { name: 'Assign employee' }).click()

    await expect.poll(() => assignPayload).toEqual({ expectedVersion: 2, employeeId: 'emp-1', confirm: false })
})

async function openConfirmed(page: Page, withWork = false) {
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

    if (withWork) {
        await setupTokyoBranch(
            page,
            ['appointments_tasks.view_branch', 'appointments_tasks.update_assigned_task', 'catalogs.view'],
            [...allAppointmentFeatures, 'catalogs']
        )
        await page.route('**/customer-sources?*', r => ok(r, [{ id: 'src', name: 'Referral', isActive: true }]))
        await page.route('**/payment-methods?*', r =>
            ok(r, [
                { id: 'card', name: 'Card', isActive: true },
                { id: 'cash', name: 'Cash', isActive: true },
            ])
        )
    } else await setupTokyoBranch(page, ['appointments_tasks.view_branch'])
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
}

test('work split payment and work retry', async ({ page }) => {
    const sent: { requestId: string; payments: unknown[] }[] = []
    await page.route('**/appointments/apt-ro/work', async r => {
        if (r.request().method() === 'POST') {
            sent.push(r.request().postDataJSON())
            if (sent.length === 1) return r.abort()
            return ok(r, { revision: 1 })
        }
        return ok(r, {
            canManage: false,
            revisions:
                sent.length < 2
                    ? []
                    : [
                          {
                              revision: 1,
                              employeeId: 'emp-1',
                              actorMemberId: 'member',
                              startAt: '2027-01-01T01:00:00Z',
                              serviceEndAt: '2027-01-01T02:00:00Z',
                              submittedAt: '2027-01-01T02:00:00Z',
                              currency: 'JPY',
                              points: '1000',
                              discount: '500',
                              source: { id: 'src', name: 'Referral', fixedFee: '0', percentage: '3', currency: null },
                              payments: [],
                              paid: '0',
                              sampleGross: '1000',
                          },
                      ],
        })
    })
    await openConfirmed(page, true)
    await page.locator('.fc-event', { hasText: 'Aiko Tanaka' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByRole('button', { name: 'Complete service' }).click()
    await dialog.getByRole('button', { name: 'Add payment' }).click()
    await dialog.getByLabel('Amount', { exact: true }).first().fill('3000')
    await dialog.getByLabel('Amount', { exact: true }).last().fill('4000')
    await dialog.getByLabel('App points').fill('1000')
    await dialog.getByLabel('Discount').fill('500')
    await expect(dialog.getByLabel('Sample gross')).toHaveText(/8,?000/)

    await chooseOption(page, 'Booking source', 'Referral')
    await page.getByRole('combobox', { name: 'Currency' }).click()
    await page.getByRole('option', { name: /JPY/ }).click()
    await dialog.getByRole('button', { name: 'Remove payment' }).first().click()
    await dialog.getByRole('button', { name: 'Remove payment' }).click()
    await dialog.getByLabel('App points').fill('0')
    await dialog.getByRole('button', { name: 'Submit for review' }).click()
    await expect(dialog.getByText('Enter a payment or positive points.')).toBeVisible()
    await dialog.getByLabel('App points').fill('1000')
    await page.getByRole('button', { name: 'Submit for review' }).click()
    await page.getByRole('button', { name: 'Retry' }).click()
    await expect(page.getByText('Pending review', { exact: true })).toBeVisible()
    expect(sent).toHaveLength(2)
    expect(sent[1].requestId).toBe(sent[0].requestId)
    expect(sent[1].payments).toEqual([])
})

test('manager reviews work history and corrects split payments from the list in Vietnamese', async ({ page }) => {
    const current = {
        revision: 2,
        appointmentVersion: 1,
        employeeId: 'emp-1',
        actorMemberId: 'member',
        startAt: '2027-01-01T01:00:00Z',
        serviceEndAt: '2027-01-01T02:00:00Z',
        submittedAt: '2027-01-01T03:00:00Z',
        currency: 'JPY',
        points: '0',
        discount: '0',
        notes: 'Checked',
        source: { id: 'old', name: 'Original source', currency: 'JPY', percentage: '5', fixedFee: '10' },
        payments: [{ methodId: 'old-method', methodName: 'Original cash', methodPercentage: '1', amount: '7000' }],
        paid: '7000',
        sampleGross: '7000',
    }
    await page.route('**/appointments/apt-ro/work', r => ok(r, { canManage: true, revisions: [current] }))
    await page.route('**/appointments/apt-ro/work/history', r =>
        ok(r, { canManage: true, revisions: [current, { ...current, revision: 1, notes: 'First submission' }] })
    )
    await page.route('**/appointments/apt-ro/work/revisions', r => ok(r, { revision: 3 }))
    await openConfirmed(page, true)
    await page.getByRole('tab', { name: 'List', exact: true }).click()
    await page.getByRole('button', { name: 'Tiếng Việt' }).click()
    await page
        .getByRole('row', { name: /Aiko Tanaka/ })
        .getByRole('button')
        .click()
    const dialog = page.getByRole('dialog')
    await dialog.getByRole('button', { name: 'Chờ duyệt' }).click()
    await dialog.getByRole('button', { name: 'Lịch sử chỉnh sửa' }).click()
    await expect(dialog.getByText('First submission')).toBeVisible()
    await dialog.getByRole('button', { name: 'Sửa thanh toán' }).click()
    await expect(dialog.getByRole('combobox', { name: 'Loại tiền' })).toBeDisabled()
    await dialog.getByRole('button', { name: 'Thêm khoản thanh toán' }).click()
    await dialog.getByRole('combobox', { name: 'Phương thức thanh toán' }).last().click()
    await page.getByRole('option', { name: 'Card' }).click()
    await dialog.getByLabel('Số tiền', { exact: true }).last().fill('500.125')
    await expect(dialog.getByLabel('Doanh thu mẫu')).toHaveText('7500.125')
    const saving = page.waitForRequest(r => r.url().endsWith('/work/revisions'))
    await dialog.getByRole('button', { name: 'Lưu phiên bản' }).click()
    expect((await saving).postDataJSON()).toMatchObject({
        expectedRevision: 2,
        expectedVersion: 1,
        bookingSourceId: 'old',
        payments: [
            { methodId: 'old-method', amount: '7000' },
            { methodId: 'card', amount: '500.125' },
        ],
    })
})

test('read-only user cannot move events or mutate appointments', async ({ page }) => {
    await openConfirmed(page)
    await expect(page.locator('.appointments-calendar')).toHaveAttribute('data-readonly', 'true')
    await expect(page.getByRole('button', { name: 'New appointment' })).toHaveCount(0)

    await page.locator('.fc-event', { hasText: 'Aiko Tanaka' }).click()
    const dialog = page.getByRole('dialog')
    await expect(dialog.getByText(/Read-only access/)).toBeVisible()
    await expect(dialog.getByLabel('Start time')).toBeDisabled()
    await expect(dialog.getByLabel('Employee', { exact: true })).toHaveValue('Linh (E01)')
    await expect(dialog.getByLabel('Notes')).toHaveJSProperty('readOnly', true)
    await expect(dialog.getByRole('radio')).toHaveCount(0)
    await expect(dialog.getByRole('tab', { name: 'Change history' })).toBeVisible()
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
    await page.route('**/appointments?*', r =>
        ok(r, { items: [], page: 1, pageSize: 20, totalCount: 0, branchTimeZone: 'Asia/Tokyo' })
    )
    await page.route('**/appointments/unassigned*', r => ok(r, []))
    await page.goto('/#overview')
    await chooseOption(page, 'Branch', 'Tokyo Flagship')
    await page.getByRole('link', { name: 'Appointments' }).click()
    const filters = page.getByRole('button', { name: 'Filters', exact: true })
    await filters.click()
    await expect(page.getByText('From date', { exact: true })).toBeVisible()
    await page.keyboard.press('Escape')
    const planner = page.locator('.appointments-calendar')
    const current = planner.locator('time[aria-current="date"]')
    await expect(current).toHaveAttribute('datetime', todayTokyo())
    await expect(planner.locator('th time')).toHaveCount(7)
    await planner.locator('.fc-next-button').click()
    await expect(current).toHaveCount(0)
    await planner.getByRole('button', { name: 'Today', exact: true }).click()
    await expect(current).toHaveAttribute('datetime', todayTokyo())
    for (const width of [1440, 390, 320]) {
        await page.setViewportSize({ width, height: 740 })
        await expect(planner.getByRole('button', { name: 'Month', exact: true })).toBeInViewport({ ratio: 1 })
        await expect(planner.locator('.fc-toolbar-title')).toBeInViewport({ ratio: 1 })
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

    await planner.getByRole('button', { name: 'Month', exact: true }).click()
    await planner.locator('.fc-next-button').click()
    const month = await planner.locator('.fc-toolbar-title').innerText()
    await page.getByRole('tab', { name: 'List', exact: true }).click()
    await page.getByRole('tab', { name: 'Calendar', exact: true }).click()
    await expect(planner.locator('.fc-toolbar-title')).toHaveText(month)
})

test('mobile opens the branch day, keeps a readable week and exposes the next page', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 })
    // Wednesday in Tokyo, Tuesday in UTC.
    const tuesday = new Date()
    tuesday.setUTCHours(16, 0, 0, 0)
    tuesday.setUTCDate(tuesday.getUTCDate() - ((tuesday.getUTCDay() + 5) % 7) - 7)
    await page.clock.setFixedTime(tuesday)
    await setupTokyoBranch(page, managerPermissions)
    const day = nextIsoDay(tuesday.toISOString().slice(0, 10))
    const booking = {
        id: 'appointment',
        customerCode: '1',
        customerName: 'Aiko Tanaka',
        status: 'confirmed',
        localStart: day + 'T10:00',
        localServiceEnd: day + 'T11:00',
        services: [],
        version: 1,
    }
    await page.route('**/appointments/calendar?*', r => ok(r, { items: [booking], branchTimeZone: 'Asia/Tokyo' }))
    await page.route('**/appointments/unassigned*', r => ok(r, []))
    await page.route('**/appointments?*', r => {
        const current = Number(new URL(r.request().url()).searchParams.get('page'))
        return ok(r, {
            items: Array.from({ length: current === 1 ? 20 : 1 }, (_, i) => ({ ...booking, id: String(i) })),
            page: current,
            pageSize: 20,
            totalCount: 21,
            branchTimeZone: 'Asia/Tokyo',
        })
    })
    await page.goto('/')
    await chooseOption(page, 'Branch', 'Tokyo Flagship')
    await page.getByRole('link', { name: 'Open calendar' }).click()
    await expect(page.locator('.fc-timeGridDay-view th[data-date]')).toHaveAttribute('data-date', day)
    await page.getByRole('button', { name: 'Week', exact: true }).click()
    await expect(page.locator('.fc-timeGridWeek-view .fc-event')).toBeInViewport({ ratio: 0.95 })
    const time = page.locator('.fc-event-time')
    expect(await time.evaluate(el => el.scrollWidth <= el.clientWidth)).toBe(true)
    await page.getByRole('tab', { name: 'List', exact: true }).click()
    await page.setViewportSize({ width: 320, height: 720 })
    const next = page.getByRole('button', { name: /next page/i })
    await expect(next).toBeInViewport({ ratio: 1 })
    await next.click()
    await expect(page.getByRole('rowheader')).toHaveCount(1)
})

test('overview removes branch data on scope change and uses dated shifts', async ({ page }) => {
    await workspace(page, ['availability.view_branch'], ['availability', 'employees'])
    const now = new Date()
    await page.clock.setFixedTime(now)
    const day = new Intl.DateTimeFormat('sv-SE', { timeZone: 'Asia/Ho_Chi_Minh' }).format(now)
    await page.route('**/availability/schedule**', r =>
        ok(r, {
            version: 1,
            rows: r.request().url().includes('/branches/A/')
                ? [
                      {
                          employeeId: 'linh',
                          name: 'Linh',
                          week: [{ weekday: new Date(day).getUTCDay(), periods: [{ start: 540, end: 720 }] }],
                          exceptions: [{ day, dayOff: false, periods: [{ start: 600, end: 780 }] }],
                      },
                  ]
                : [],
        })
    )
    await page.goto('/')
    await chooseOption(page, 'Branch', 'Branch A')
    await expect(page.getByText('10:00–13:00')).toBeVisible()
    await expect(page.locator('.daily-agenda')).toHaveCount(0)
    await chooseOption(page, 'Branch', 'Branch B')
    await expect(page.getByText('No shifts scheduled')).toBeVisible()
    await expect(page.getByText('Linh')).toHaveCount(0)
})

test('creating a booking drops ineligible options when the time changes', async ({ page }) => {
    const today = todayTokyo()
    await setupTokyoBranch(
        page,
        managerPermissions.filter(code => code !== 'customers.add')
    )
    await page.route('**/appointments/calendar?*', r => ok(r, { items: [], branchTimeZone: 'Asia/Tokyo' }))
    await page.route('**/appointments/check', r => {
        const { localStart, excludeAppointmentId } = r.request().postDataJSON()
        expect(excludeAppointmentId).toBeUndefined()
        const early = localStart.endsWith('T10:00:00')
        return ok(r, {
            eligibleEmployees: early ? [{ id: 'emp-1', code: 'E01', fullName: 'Linh' }] : [],
            unavailableEmployees: [{ id: 'emp-2', code: 'E02', fullName: 'Mai', reason: 'slot_conflict' }],
            hasUnassignedPlace: early,
            window: {
                startUtc: today + 'T01:00:00Z',
                serviceEndUtc: today + 'T02:00:00Z',
                cleanupEndUtc: today + 'T02:00:00Z',
            },
        })
    })
    await page.goto('/')
    await chooseOption(page, 'Branch', 'Tokyo Flagship')
    await page.getByRole('button', { name: 'New appointment' }).click()
    const dialog = page.getByRole('dialog')
    await expect(dialog.getByRole('tab')).toHaveCount(0)
    await chooseOption(page, 'Customer', 'Aiko Tanaka (#101)')
    await dialog.getByLabel('Linh (E01)').check()
    await expect(dialog.getByText(/Mai \(E02\)|Unavailable employees/)).toHaveCount(0)
    await dialog.getByLabel('Start time').fill('12:30')
    await expect(dialog.getByText('No employees are available for this time slot.')).toBeVisible()
    await expect(dialog.getByLabel('Linh (E01)')).toHaveCount(0)
    await expect(dialog.getByRole('button', { name: 'Create appointment' })).toBeDisabled()
    await dialog.getByLabel('Start time').fill('10:00')
    await dialog.getByLabel('Notes').click()
    await dialog.getByLabel('Linh (E01)').check()
    let created: unknown
    await page.route('**/branches/*/appointments', r => {
        created = r.request().postDataJSON()
        return ok(r, {})
    })
    await dialog.getByRole('button', { name: 'Create appointment' }).click()
    await expect(dialog).toBeHidden()
    expect(created).toMatchObject({
        customerId: 'cust-1',
        employeeId: 'emp-1',
        serviceIds: ['svc-1'],
        localStart: today + 'T10:00:00',
    })
})

test('one mobile dialog edits a booking, shows its history and cancels with the latest version', async ({ page }) => {
    await page.setViewportSize({ width: 360, height: 740 })
    const day = todayTokyo()
    const booking = {
        id: 'apt-edit',
        customerId: 'cust-1',
        customerName: 'Aiko Tanaka',
        customerCode: '101',
        status: 'confirmed',
        employeeId: 'emp-1',
        employeeName: 'Linh',
        employeeCode: 'E01',
        serviceIds: ['svc-1'],
        services: [{ id: 'svc-1', name: 'Gel Nail' }],
        localStart: day + 'T10:00',
        localServiceEnd: day + 'T11:00',
        notes: 'VIP guest',
        version: 4,
        history: [],
        branchTimeZone: 'Asia/Tokyo',
    }
    await setupTokyoBranch(page, managerPermissions)
    let serviceReads = 0
    page.on('request', request => {
        if (new URL(request.url()).pathname.endsWith('/services')) serviceReads++
    })
    await page.route('**/appointments/calendar?*', r => ok(r, { items: [booking], branchTimeZone: 'Asia/Tokyo' }))
    await page.route('**/appointments/apt-edit', r => ok(r, booking))
    await page.route('**/appointments/check', r => {
        expect(r.request().postDataJSON().excludeAppointmentId).toBe(booking.id)
        return ok(r, {
            eligibleEmployees: [{ id: 'emp-1', code: 'E01', fullName: 'Linh' }],
            hasUnassignedPlace: true,
            window: {
                startUtc: day + 'T01:00:00Z',
                serviceEndUtc: day + 'T02:00:00Z',
                cleanupEndUtc: day + 'T02:00:00Z',
            },
        })
    })
    const history = {
        id: 'log',
        eventType: 'rescheduled',
        previousStartAt: day + 'T01:00:00Z',
        newStartAt: day + 'T00:30:00Z',
        occurredAt: day + 'T01:00:00Z',
        previousStatus: 'confirmed',
        newStatus: 'confirmed',
    }
    const moved = { ...booking, version: 5, localStart: day + 'T09:30', history: [history] }
    await page.route('**/appointments/apt-edit/move', r => {
        expect(r.request().postDataJSON()).toEqual({
            expectedVersion: 4,
            localStart: day + 'T09:30:00',
            localEnd: day + 'T11:00:00',
            serviceIds: ['svc-1'],
        })
        return ok(r, moved)
    })
    await page.route('**/appointments/apt-edit/cancel', r => {
        expect(r.request().postDataJSON()).toEqual({ expectedVersion: 5, reason: 'Customer request' })
        return ok(r, {
            ...moved,
            version: 6,
            status: 'cancelled',
            history: [{ ...history, eventType: 'cancelled', newStatus: 'cancelled', reason: 'Customer request' }],
        })
    })
    await page.goto('/')
    await chooseOption(page, 'Branch', 'Tokyo Flagship')
    await page.getByRole('button', { name: /Aiko Tanaka/ }).click()
    const dialog = page.getByRole('dialog', { name: 'Appointment details' })
    await expect(dialog.getByLabel('Customer', { exact: true })).toHaveJSProperty('readOnly', true)
    await expect(dialog.getByLabel('Linh (E01)')).toBeChecked()
    const beforeMove = serviceReads
    await dialog.getByLabel('Start time').fill('09:30')
    await dialog.getByRole('button', { name: 'Save schedule' }).click()
    await expect(dialog.getByLabel('Linh (E01)')).toBeChecked()
    await expect(dialog.getByLabel('Start time')).toHaveValue('09:30')
    await dialog.getByRole('tab', { name: 'Change history' }).click()
    await expect(dialog.getByText('Rescheduled')).toBeVisible()
    await expect(dialog.getByText(/10:00.*→.*09:30/)).toBeVisible()
    await dialog.getByRole('tab', { name: 'Cancel' }).click()
    await dialog.getByLabel('Cancellation reason (optional)').fill('Customer request')
    await dialog.getByRole('tab', { name: 'Change history' }).click()
    await dialog.getByRole('tab', { name: 'Cancel' }).click()
    await expect(dialog.getByLabel('Cancellation reason (optional)')).toHaveValue('Customer request')
    await dialog.getByRole('button', { name: 'Cancel appointment' }).click()
    await expect(page.getByRole('dialog')).toHaveCount(1)
    await expect(dialog.getByText('Cancelled', { exact: true })).toBeVisible()
    await expect(dialog.getByRole('tab', { name: 'Cancel' })).toHaveCount(0)
    await expect(dialog.getByLabel('Start time')).toBeDisabled()
    await dialog.getByRole('tab', { name: 'Change history' }).click()
    await expect(dialog.getByText('Customer request')).toBeVisible()
    expect(serviceReads).toBe(beforeMove)
})

async function openDraft(page: Page) {
    await setupTokyoBranch(page, managerPermissions)
    await page.route('**/appointments/calendar?*', r => ok(r, { items: [], branchTimeZone: 'Asia/Tokyo' }))
    await page.goto('/')
    await chooseOption(page, 'Branch', 'Tokyo Flagship')
    await page.getByRole('button', { name: 'New appointment' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByLabel('Notes').fill('draft')
    return dialog
}

async function allowBooking(page: Page, day: string) {
    await page.route('**/appointments/check', r =>
        ok(r, {
            eligibleEmployees: [{ id: 'emp-1', code: 'E01', fullName: 'Linh' }],
            hasUnassignedPlace: true,
            window: {
                startUtc: day + 'T01:00:00Z',
                serviceEndUtc: day + 'T02:00:00Z',
                cleanupEndUtc: day + 'T02:00:00Z',
            },
        })
    )
}

test('manual booking dates skip availability for impossible dates and accept leap day', async ({ page }) => {
    await page.clock.install()
    await allowBooking(page, todayTokyo())
    const dialog = await openDraft(page)
    const employee = dialog.getByLabel('Linh (E01)')
    await expect(employee).toBeVisible()
    const checks: string[] = []
    page.on('request', request => {
        if (request.url().endsWith('/appointments/check')) checks.push(request.postDataJSON().localStart.slice(0, 10))
    })
    const date = dialog.getByRole('textbox', { name: /^Date/ })
    await date.fill('2026-02-31')
    await date.blur()
    await page.clock.fastForward(1000)
    await expect(date).toHaveAccessibleDescription('Enter a valid date (YYYY-MM-DD).')
    await expect(employee).toHaveCount(0)
    await date.fill('2028-02-29')
    await expect(employee).toBeVisible()
    await expect(date).toHaveAttribute('aria-invalid', 'false')
    expect(checks).toEqual(['2028-02-29'])
})

test('manual date filters reject nonexistent days and still enforce the date range', async ({ page }) => {
    await setupTokyoBranch(page, managerPermissions)
    await page.route('**/appointments/calendar?*', r => ok(r, { items: [], branchTimeZone: 'Asia/Tokyo' }))
    await page.goto('/#overview')
    await chooseOption(page, 'Branch', 'Tokyo Flagship')
    await page.getByRole('link', { name: 'Appointments' }).click()
    await page.getByRole('button', { name: 'Filters', exact: true }).click()
    const from = page.getByLabel('From date', { exact: true })
    const to = page.getByLabel('To date', { exact: true })
    await from.fill('2026-02-31')
    await expect(from).toHaveAccessibleDescription('Enter a valid date (YYYY-MM-DD).')
    await to.fill('2027-02-29')
    await expect(to).toHaveAccessibleDescription('Enter a valid date (YYYY-MM-DD).')
    await from.fill('2028-02-29')
    await to.fill('2028-02-28')
    await expect(to).toHaveAccessibleDescription('Start date must be on or before end date.')
    await to.fill('2028-02-29')
    await expect(to).toHaveAttribute('aria-invalid', 'false')
})

test('a rejected booking keeps the editable form and allows a corrected request', async ({ page }) => {
    await allowBooking(page, todayTokyo())
    const submitted: { requestId: string; localStart: string }[] = []
    await page.route('**/branches/*/appointments', r => {
        submitted.push(r.request().postDataJSON())
        if (submitted.length === 1)
            return r.fulfill({ status: 409, json: { success: false, error: { code: 'appointments.slot_conflict' } } })
        return ok(r, { id: 'corrected' })
    })
    const dialog = await openDraft(page)
    await chooseOption(page, 'Customer', 'Aiko Tanaka (#101)')
    await dialog.getByLabel('Linh (E01)').check()
    const create = dialog.getByRole('button', { name: 'Create appointment' })
    await create.click()
    await expect(dialog.getByRole('alert')).toBeVisible()
    await expect(dialog.getByLabel('Notes')).toHaveValue('draft')
    await dialog.getByLabel('Start time').fill('11:30')
    await dialog.getByLabel('Notes').click()
    await dialog.getByLabel('Linh (E01)').check()
    await create.click()
    await expect(dialog).toBeHidden()
    expect(submitted[1].localStart).toContain('11:30')
    expect(submitted[1].requestId).not.toBe(submitted[0].requestId)
})

for (const savedFirst of [true, false]) {
    test('retry sends the original booking after a lost response, saved first: ' + savedFirst, async ({ page }) => {
        const day = todayTokyo()
        const booking = {
            id: 'apt-retry',
            customerId: 'cust-1',
            customerName: 'Aiko Tanaka',
            customerCode: '101',
            status: 'confirmed',
            employeeId: 'emp-1',
            employeeName: 'Linh',
            employeeCode: 'E01',
            serviceIds: ['svc-1'],
            services: [{ id: 'svc-1', name: 'Gel Nail' }],
            localStart: day + 'T10:00',
            localServiceEnd: day + 'T11:00',
            notes: 'draft',
            version: 1,
            history: [],
            branchTimeZone: 'Asia/Tokyo',
        }
        await allowBooking(page, day)
        const submitted: unknown[] = []
        const saved = new Set<string>()
        await page.route('**/branches/*/appointments', r => {
            const body = r.request().postDataJSON()
            submitted.push(body)
            if (savedFirst || submitted.length > 1) saved.add(body.requestId)
            if (submitted.length === 1) return savedFirst ? r.abort('failed') : r.fulfill({ status: 503 })
            return ok(r, { ...booking, requestId: body.requestId })
        })
        await page.route('**/appointments/apt-retry', r => ok(r, booking))
        const dialog = await openDraft(page)
        await chooseOption(page, 'Customer', 'Aiko Tanaka (#101)')
        await dialog.getByLabel('Linh (E01)').check()
        await dialog.getByRole('button', { name: 'Create appointment' }).click()
        await expect(dialog.getByRole('alert')).toContainText('10:00')
        await expect(dialog.getByLabel('Start time')).toBeHidden()
        await dialog.getByRole('button', { name: 'Retry original booking' }).click()
        await expect(page.getByRole('dialog', { name: /Appointment details/ }).getByLabel('Notes')).toHaveValue('draft')
        expect(submitted).toHaveLength(2)
        expect(submitted[1]).toEqual(submitted[0])
        expect(saved.size).toBe(1)
    })
}

test('a failed background session check protects the draft until access is verified', async ({ page }) => {
    const dialog = await openDraft(page)
    await page.route('**/api/auth/session', r => r.fulfill({ status: 503 }), { times: 1 })
    await page.evaluate(() => window.dispatchEvent(new Event('focus')))
    const retry = page.getByRole('button', { name: 'Try again' })
    await expect(retry).toBeVisible()
    await expect(dialog.getByLabel('Notes')).toBeHidden()
    await retry.click()
    await expect(dialog.getByLabel('Notes')).toHaveValue('draft')
    await page.route('**/api/auth/session', r => r.fulfill({ status: 401 }))
    await page.evaluate(() => window.dispatchEvent(new Event('focus')))
    await expect(page.locator('#email')).toBeVisible()
    await expect(dialog).toHaveCount(0)
})

test('periodic session recovery waits for branch access and discards a draft after revocation', async ({ page }) => {
    await page.clock.install()
    const dialog = await openDraft(page)
    await page.route('**/api/auth/session', r => r.fulfill({ status: 503 }), { times: 1 })
    await page.clock.fastForward(60_000)
    const retry = page.getByRole('button', { name: 'Try again' })
    await expect(retry).toBeVisible()
    let release!: () => void
    const pending = new Promise<void>(resolve => {
        release = resolve
    })
    await page.route('**/organizations/*/access?branchId=A', async r => {
        await pending
        return ok(r, {
            organizationId: 'salon',
            memberId: 'member',
            branchId: 'A',
            enabledFeatures: allAppointmentFeatures,
            permissions: managerPermissions.filter(code => code !== 'appointments_tasks.create'),
            sources: [],
        })
    })
    const verifying = page.waitForRequest('**/organizations/*/access?branchId=A')
    await retry.click()
    await verifying
    await expect(dialog.getByLabel('Notes')).toBeHidden()
    release()
    await expect(page.getByRole('heading', { name: 'Overview' })).toBeVisible()
    await expect(dialog).toHaveCount(0)
    await expect(page.getByRole('button', { name: 'New appointment' })).toHaveCount(0)
})

test('a sign-out in another tab clears a protected draft', async ({ page }) => {
    await openDraft(page)
    await page.route('**/api/auth/session', r => r.fulfill({ status: 503 }), { times: 1 })
    await page.evaluate(() => window.dispatchEvent(new Event('focus')))
    await expect(page.getByRole('button', { name: 'Try again' })).toBeVisible()
    await page.route('**/api/auth/session', r => r.fulfill({ status: 401 }))
    await page.evaluate(() => {
        const channel = new BroadcastChannel('salonos.auth')
        channel.postMessage(null)
        channel.close()
    })
    await expect(page.locator('#email')).toBeVisible()
    await expect(page.getByRole('dialog', { includeHidden: true })).toHaveCount(0)
})

test('calendar and list open early appointments in branch time without loading the inactive view', async ({ page }) => {
    const day = todayTokyo()
    const booking = {
        id: 'early',
        customerName: 'Aiko Tanaka',
        customerId: 'cust-1',
        customerCode: '101',
        status: 'confirmed',
        employeeId: 'emp-1',
        employeeName: 'Linh',
        employeeCode: 'E01',
        serviceIds: ['svc-1'],
        services: [{ id: 'svc-1', name: 'Gel Nail' }],
        localStart: day + 'T04:00',
        localServiceEnd: day + 'T05:00',
        version: 1,
        history: [],
        branchTimeZone: 'Asia/Tokyo',
    }
    await setupTokyoBranch(page, managerPermissions)
    const reads = { list: 0, calendar: 0 }
    await page.route('**/appointments/calendar?*', r => {
        reads.calendar++
        return ok(r, { items: [booking], branchTimeZone: 'Asia/Tokyo' })
    })
    await page.route('**/appointments/unassigned*', r => ok(r, []))
    await page.route('**/appointments?*', r => {
        reads.list++
        return ok(r, { items: [booking], page: 1, pageSize: 20, totalCount: 1 })
    })
    await page.route('**/appointments/early', r => ok(r, booking))
    await allowBooking(page, day)
    await page.goto('/')
    await chooseOption(page, 'Branch', 'Tokyo Flagship')
    await page.getByRole('link', { name: 'Open calendar' }).click()
    const calendar = page.locator('.appointments-calendar')
    await expect(calendar.locator('.fc-timeGridWeek-view')).toBeVisible()
    expect(reads.list).toBe(0)
    const dialog = page.getByRole('dialog')
    for (const view of ['Week', 'Day', 'List']) {
        if (view === 'Day') await calendar.getByRole('button', { name: 'Day', exact: true }).click()
        if (view === 'List') {
            await page.getByRole('tab', { name: 'List', exact: true }).click()
            await page.getByRole('button', { name: 'Open', exact: true }).click()
        } else {
            await calendar.locator('.fc-event', { hasText: 'Aiko Tanaka' }).click()
        }
        await expect(dialog.getByLabel('Start time')).toHaveValue('04:00')
        await page.keyboard.press('Escape')
        await expect(dialog).toBeHidden()
    }
    const calendarReads = reads.calendar
    await page.getByRole('button', { name: 'Filters', exact: true }).click()
    const listed = page.waitForResponse('**/appointments?*')
    await page.getByLabel('Include cancelled').check()
    await listed
    await chooseOption(page, 'Employee', 'Mai (E02)')
    await page.keyboard.press('Escape')
    expect(reads.calendar).toBe(calendarReads)
})

test('failed queue, service and customer reads retry independently and keep the booking draft', async ({ page }) => {
    await setupTokyoBranch(
        page,
        managerPermissions.filter(code => code !== 'customers.add')
    )
    await allowBooking(page, todayTokyo())
    await page.route('**/appointments/calendar?*', r => ok(r, { items: [], branchTimeZone: 'Asia/Tokyo' }))
    await page.goto('/')
    await chooseOption(page, 'Branch', 'Tokyo Flagship')
    await expect(page.getByRole('link', { name: 'Open calendar' })).toBeVisible()
    await page.route('**/appointments/unassigned*', r => ok(r, []))
    for (const path of [
        '**/appointments/unassigned*',
        '**/organizations/*/customers/responsible-employees*',
        '**/organizations/*/services*',
        '**/organizations/*/customers?*',
    ]) {
        await page.route(path, r => r.fulfill({ status: 500 }), { times: 1 })
    }
    await page.getByRole('link', { name: 'Open calendar' }).click()
    const queue = page.getByRole('alert').filter({ hasText: 'Could not load the unassigned queue' })
    await expect(page.locator('.appointments-calendar')).toBeVisible()
    await queue.getByRole('button').click()
    await expect(queue).toBeHidden()
    const employeeFilter = page.getByRole('alert').filter({ hasText: 'Could not load the employee filter' })
    await employeeFilter.getByRole('button').click()
    await expect(employeeFilter).toBeHidden()
    const create = page.getByRole('button', { name: 'New appointment' })
    await create.click()
    const dialog = page.getByRole('dialog')
    await expect(dialog.getByRole('button', { name: 'New customer' })).toHaveCount(0)
    await dialog.getByLabel('Notes').fill('Keep this draft')
    await dialog.getByLabel('Start time').fill('11:30')
    const customers = dialog.getByRole('alert').filter({ hasText: 'Could not load customers' })
    await dialog.getByRole('alert').filter({ hasText: 'Could not load services' }).getByRole('button').click()
    await expect(customers).toBeVisible()
    await dialog.getByText('Gel Nail').click()
    await customers.getByRole('button').click()
    await chooseOption(page, 'Customer', 'Aiko Tanaka (#101)')
    await expect(dialog.getByLabel('Notes')).toHaveValue('Keep this draft')
    await expect(dialog.getByLabel('Start time')).toHaveValue('11:30')
    await page.keyboard.press('Escape')
    await expect(dialog).toBeHidden()
    await expect(create).toBeFocused()
})

test('creation requires customer viewing even with permission to add a customer', async ({ page }) => {
    await setupTokyoBranch(page, [...managerPermissions.filter(p => p !== 'customers.view'), 'customers.add'])
    await page.route('**/appointments/calendar?*', r => ok(r, { items: [], branchTimeZone: 'Asia/Tokyo' }))
    await page.route('**/appointments/unassigned*', r => ok(r, []))
    await page.goto('/')
    await chooseOption(page, 'Branch', 'Tokyo Flagship')
    const open = page.getByRole('link', { name: 'Open calendar' })
    await expect(open).toBeVisible()
    const create = page.getByRole('button', { name: 'New appointment' })
    await expect(create).toHaveCount(0)
    await open.click()
    await expect(page.locator('.appointments-calendar')).toBeVisible()
    await expect(create).toHaveCount(0)
    const slots = page.locator('.appointments-calendar .fc-timegrid-slot-lane')
    await slots.nth(18).dragTo(slots.nth(20))
    await expect(page.getByRole('dialog')).toHaveCount(0)
})
