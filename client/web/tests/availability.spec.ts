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
    await expect(page.getByText('Không có lịch làm', { exact: true })).toHaveCount(6)
    await page.getByRole('tab', { name: 'Lịch ngoại lệ' }).click()
    await page.getByRole('button', { name: 'Thêm ngoại lệ' }).click()
    await page.getByRole('dialog').getByRole('button', { name: 'Lưu' }).click()
    await expect(page.getByRole('cell', { name: 'Nghỉ cả ngày', exact: true })).toBeVisible()
    await page.getByRole('button', { name: 'Khôi phục lịch tuần' }).click()
    await expect.poll(() => version).toBe(3)
    await expect(page.getByRole('cell', { name: 'Nghỉ cả ngày', exact: true })).toHaveCount(0)
    await expect(page.getByText('Tuần này không có ngoại lệ.')).toBeVisible()
})
