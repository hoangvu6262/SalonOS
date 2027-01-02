import { expect, test } from '@playwright/test'
import { workspace, ok, chooseOption } from './workspace'

test('personal schedule has no editing controls', async ({ page }) => {
    await workspace(page, ['availability.view_own'], ['availability', 'employees'])
    await page.route('**/availability/schedule?*', r =>
        ok(r, {
            version: 1,
            rows: [
                {
                    employeeId: 'a',
                    name: 'Linh',
                    week: [
                        {
                            weekday: 1,
                            periods: [
                                { start: 540, end: 720 },
                                { start: 780, end: 1080 },
                            ],
                        },
                    ],
                    exceptions: [],
                },
            ],
        })
    )
    await page.goto('/#working-schedule')
    await chooseOption(page, 'Branch', 'Branch A')
    await expect(page.getByText('Linh').first()).toBeVisible()
    await expect(page.getByRole('button', { name: 'Add exception' })).toHaveCount(0)
})

test('rejects overlapping periods and copies split hours', async ({ page }) => {
    await workspace(page, ['availability.view_branch', 'availability.manage'], ['availability', 'employees'])
    let submitted: unknown
    await page.route('**/availability/schedule**', r => {
        if (r.request().method() === 'PUT') {
            submitted = r.request().postDataJSON()
            return ok(r, 2)
        }
        return ok(r, {
            version: 1,
            rows: [
                {
                    employeeId: 'a',
                    name: 'Linh',
                    week: [{ weekday: 1, periods: [{ start: 540, end: 720 }] }],
                    exceptions: [],
                },
            ],
        })
    })
    await page.goto('/#working-schedule')
    await chooseOption(page, 'Branch', 'Branch A')
    await page.getByRole('button', { name: /Linh Mon/ }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByLabel('Tue').check()
    await dialog.getByRole('button', { name: 'Add working period' }).click()
    await dialog.getByLabel('From').last().fill('11:30')
    await dialog.getByLabel('To', { exact: true }).last().fill('18:00')
    await dialog.getByRole('button', { name: 'Save' }).click()
    await expect(dialog.getByText('Overlapping periods')).toBeVisible()
    await dialog.getByLabel('From').last().fill('13:00')
    await dialog.getByRole('button', { name: 'Save' }).click()
    const periods = [
        { start: 540, end: 720 },
        { start: 780, end: 1080 },
    ]
    await expect
        .poll(() => submitted)
        .toEqual({
            week: [
                { weekday: 1, periods },
                { weekday: 2, periods },
            ],
            exception: null,
            expectedVersion: 1,
        })
})

test('day off and restore on a narrow Vietnamese schedule', async ({ page }) => {
    await workspace(page, ['availability.view_branch', 'availability.manage'], ['availability', 'employees'])
    let version = 1
    let exceptions: { day: string; dayOff: boolean; remove: boolean; periods: unknown[] }[] = []
    await page.route('**/availability/schedule**', r => {
        if (r.request().method() === 'PUT') {
            const edit = r.request().postDataJSON()
            expect(edit.expectedVersion).toBe(version)
            expect(edit.week).toEqual([])
            expect(edit.exception.periods).toEqual([])
            expect(edit.exception.dayOff).toBe(!edit.exception.remove)
            exceptions = edit.exception.remove ? [] : [edit.exception]
            return ok(r, ++version)
        }
        return ok(r, {
            version,
            rows: [
                {
                    employeeId: 'a',
                    name: 'Linh',
                    week: [{ weekday: 1, periods: [{ start: 540, end: 720 }] }],
                    exceptions,
                },
            ],
        })
    })
    await page.goto('/#working-schedule')
    await chooseOption(page, 'Branch', 'Branch A')
    await page.getByRole('button', { name: 'Tiếng Việt' }).click()
    await page.setViewportSize({ width: 390, height: 844 })
    const viewport = page.locator('.admin-table-surface')
    const employee = page.getByRole('rowheader', { name: 'Linh' })
    const initial = await employee.boundingBox()
    await expect(page.getByRole('button', { name: /Linh .*Không có lịch làm/ })).toHaveCount(6)
    for (const width of [320, 390]) {
        await page.setViewportSize({ width, height: 844 })
        expect(await page.locator('.app-shell__body').evaluate(el => el.scrollWidth <= el.clientWidth)).toBe(true)
        await expect(page.getByRole('checkbox')).toBeInViewport()
        await expect(page.getByRole('columnheader', { name: /Thứ 3/ })).toBeInViewport({ ratio: 0.99 })
        const combo = page.getByRole('combobox', { name: 'Nhân viên', exact: true })
        expect(await combo.evaluate(el => el.scrollWidth <= el.clientWidth)).toBe(true)
    }
    await viewport.evaluate(el => (el.scrollLeft = el.scrollWidth))
    await expect(page.getByRole('button', { name: /Linh CN/ })).toBeInViewport()
    expect((await employee.boundingBox())?.x).toBe(initial?.x)
    await page.getByRole('button', { name: /Linh CN/ }).click()
    await expect(page.getByRole('dialog')).toBeVisible()
    await page.keyboard.press('Escape')
    await expect(page.getByRole('dialog')).toHaveCount(0)
    await page.getByRole('tab', { name: 'Lịch ngoại lệ' }).click()
    await page.getByRole('button', { name: 'Thêm ngoại lệ' }).click()
    await page.getByRole('dialog').getByRole('button', { name: 'Lưu' }).click()
    await expect(page.getByRole('cell', { name: 'Nghỉ cả ngày', exact: true })).toBeVisible()
    await page.getByRole('button', { name: 'Khôi phục lịch tuần' }).click()
    await expect.poll(() => version).toBe(3)
    await expect(page.getByRole('cell', { name: 'Nghỉ cả ngày', exact: true })).toHaveCount(0)
    await expect(page.getByText('Tuần này không có ngoại lệ.')).toBeVisible()
})

test('week navigation and employee filters account for exceptions', async ({ page }) => {
    await page.clock.setFixedTime(new Date('2026-12-29T18:00:00Z'))
    await workspace(page, ['availability.view_branch', 'availability.manage'], ['availability', 'employees'])
    const periods = [{ start: 540, end: 720 }]
    const week = [{ weekday: 1, periods }]
    const requests: string[] = []
    await page.route('**/availability/schedule?*', r => {
        const monday = new URL(r.request().url()).searchParams.get('weekOf')!
        requests.push(monday)
        return ok(r, {
            version: 1,
            rows: [
                { employeeId: 'a', name: 'Linh', week, exceptions: [{ day: monday, dayOff: true, periods: [] }] },
                { employeeId: 'b', name: 'Mai', week: [], exceptions: [{ day: monday, dayOff: false, periods }] },
                { employeeId: 'c', name: 'An', week, exceptions: [] },
            ],
        })
    })
    await page.goto('/#working-schedule')
    await chooseOption(page, 'Branch', 'Branch A')
    const table = page.getByRole('table')
    const names = table.getByRole('rowheader')
    await expect(table.locator('thead [aria-current=date]')).toHaveAttribute('datetime', '2026-12-30')
    await page.getByRole('checkbox', { name: 'Scheduled only' }).check()
    await expect(names).toHaveText(['Mai', 'An'])
    await chooseOption(page, 'Employee', 'Linh')
    await expect(table).toHaveCount(0)
    await page.getByRole('button', { name: 'Clear filters' }).click()
    await expect(names).toHaveText(['Linh', 'Mai', 'An'])
    await chooseOption(page, 'Employee', 'Mai')
    await page.getByRole('button', { name: 'Next week' }).click()
    await expect(table.locator('thead time').first()).toHaveAttribute('datetime', '2027-01-04')
    await expect(names).toHaveText(['Mai'])
    await expect(table.locator('thead [aria-current=date]')).toHaveCount(0)
    await page.getByRole('button', { name: 'Previous week' }).click()
    await expect(table.locator('thead time').last()).toHaveAttribute('datetime', '2027-01-03')
    const picker = page.getByRole('button', { name: /Choose week/ })
    await picker.press('Enter')
    await expect(page.getByRole('button', { name: '2026-12-28', exact: true })).toBeFocused()
    await page.keyboard.press('Escape')
    await expect(picker).toBeFocused()
    await picker.click()
    await page.getByRole('button', { name: '2026-12-10' }).click()
    await expect(picker).toBeFocused()
    await expect(table.locator('thead time').first()).toHaveAttribute('datetime', '2026-12-07')
    await page.getByRole('button', { name: 'This week' }).click()
    await expect(table.locator('thead time').first()).toHaveAttribute('datetime', '2026-12-28')
    expect(requests).toEqual(['2026-12-28', '2027-01-04', '2026-12-28', '2026-12-07', '2026-12-28'])
})

test('typed exception dates must be within the selected week, including across years', async ({ page }) => {
    await workspace(page, ['availability.view_branch', 'availability.manage'], ['availability', 'employees'])
    await page.clock.setFixedTime(new Date('2026-12-30T06:00:00Z'))
    const saved: string[] = []
    await page.route('**/availability/schedule**', r => {
        if (r.request().method() === 'PUT') {
            saved.push(r.request().postDataJSON().exception.day)
            return ok(r, 2)
        }
        return ok(r, { version: 1, rows: [{ name: 'An', employeeId: 'e1', week: [], exceptions: [] }] })
    })
    await page.goto('/#working-schedule')
    await chooseOption(page, 'Branch', 'Branch A')
    await page.getByRole('tab', { name: 'Exceptions' }).click()
    const dialog = page.getByRole('dialog')
    const date = dialog.getByLabel('Date', { exact: true })
    const save = dialog.getByRole('button', { name: 'Save', exact: true })
    for (const [outside, boundary] of [
        ['2026-12-27', '2026-12-28'],
        ['2027-01-04', '2027-01-03'],
    ]) {
        await page.getByRole('button', { name: 'Add exception' }).click()
        await date.fill(outside)
        await save.click()
        await expect(date).toHaveAccessibleDescription(/2026-12-28.*2027-01-03/)
        await date.fill(boundary)
        await save.click()
        await expect(dialog).toBeHidden()
    }
    expect(saved).toEqual(['2026-12-28', '2027-01-03'])
})
