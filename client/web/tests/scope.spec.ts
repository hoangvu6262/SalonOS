import { test, expect } from '@playwright/test'
import { workspace, ok, chooseOption } from './workspace'

test('stale A cannot replace B or a fresh A', async ({ page }) => {
    await workspace(page)
    let release = () => {}
    const gate = new Promise<void>(resolve => {
        release = resolve
    })
    let calls = 0
    await page.route('**/api/v1/organizations/*/access?branchId=*', async r => {
        const branchId = new URL(r.request().url()).searchParams.get('branchId')
        const stale = branchId === 'A' && ++calls === 1
        if (stale) await gate
        await ok(r, {
            organizationId: 'salon',
            memberId: 'member',
            branchId,
            enabledFeatures: ['customers'],
            sources: [],
            permissions: [stale ? 'customers.edit' : branchId === 'B' ? 'customers.add' : 'customers.view'],
        }).catch(error => {
            if (!stale) throw error
        })
    })
    await page.goto('/')
    await chooseOption(page, 'Branch', 'Branch A')
    await expect.poll(() => calls).toBe(1)
    await chooseOption(page, 'Branch', 'Branch B')
    await expect(page.getByText('Add customers')).toBeVisible()
    await chooseOption(page, 'Branch', 'Branch A')
    await expect(page.getByText('View customers')).toBeVisible()
    release()
    await page.waitForLoadState('networkidle')
    await expect(page.getByText('Edit customers')).toHaveCount(0)
    await expect(page.getByText('Add customers')).toHaveCount(0)
    await expect(page.getByText('View customers')).toBeVisible()
})

test('branch grant cannot open organization roles', async ({ page }) => {
    await workspace(page)
    let reads = 0
    await page.route('**/api/v1/organizations/*/roles', r => {
        reads++
        return ok(r, [])
    })
    await page.route('**/api/v1/organizations/*/access?branchId=A', r =>
        ok(r, {
            organizationId: 'salon',
            memberId: 'member',
            branchId: 'A',
            enabledFeatures: ['administration', 'customers'],
            permissions: ['administration.manage_access', 'customers.view'],
            sources: [],
        })
    )
    await page.goto('/')
    await chooseOption(page, 'Branch', 'Branch A')
    await expect(page.getByText('View customers')).toBeVisible()
    await page.evaluate(() => {
        location.hash = 'roles'
    })
    await expect(page).toHaveURL(/#overview$/)
    expect(reads).toBe(0)
})

test('sign out clears scoped content while a branch request is pending', async ({ page }) => {
    await workspace(page)
    let release = () => {}
    const gate = new Promise<void>(resolve => {
        release = resolve
    })
    let started = false
    await page.route('**/api/v1/organizations/*/access?branchId=A', async route => {
        started = true
        await gate
        await ok(route, {
            organizationId: 'salon',
            memberId: 'member',
            branchId: 'A',
            enabledFeatures: ['customers'],
            permissions: ['customers.edit'],
        }).catch(() => {})
    })
    await page.route('**/api/auth/logout', r => ok(r, null))
    await page.goto('/')
    await chooseOption(page, 'Branch', 'Branch A')
    await expect.poll(() => started).toBe(true)
    await page.getByRole('button', { name: 'Account', exact: true }).click()
    await page.getByRole('menuitem', { name: 'Sign out' }).click()
    await expect(page.getByRole('button', { name: 'Sign in' })).toBeVisible()
    release()
    await expect(page.getByText('Edit customers')).toHaveCount(0)
})

test('organization refresh removes revoked administration without signing in again', async ({ page }) => {
    await workspace(page)
    let revoked = false
    await page.route('**/api/v1/organizations/*/access', route =>
        ok(route, {
            organizationId: 'salon',
            memberId: 'member',
            branchId: null,
            enabledFeatures: ['administration'],
            permissions: revoked ? [] : ['administration.manage_access'],
        })
    )
    await page.route('**/api/v1/organizations/*/roles', r => ok(r, []))
    await page.route('**/api/v1/organizations/*/permission-catalog', r => ok(r, []))
    await page.goto('/#roles')
    await page.getByRole('button', { name: 'Create role' }).click()
    await page.getByLabel('Role name').fill('Unsaved role')
    const refresh = () => page.evaluate(() => window.dispatchEvent(new Event('focus')))
    let recheck = page.waitForResponse(r => r.url().endsWith('/access'))
    await refresh()
    await recheck
    await expect(page.getByLabel('Role name')).toHaveValue('Unsaved role')
    revoked = true
    recheck = page.waitForResponse(r => r.url().endsWith('/access'))
    await refresh()
    await recheck
    await expect(page.getByRole('heading', { name: 'Overview' })).toBeVisible()
    await expect(page.getByLabel('Role name')).toHaveCount(0)
})

test('mobile workspace fits both languages with long names and a single branch', async ({ page }) => {
    await page.setViewportSize({ width: 360, height: 800 })
    await workspace(page, ['administration.manage_access'])
    await page.route('**/api/v1/organizations/*/my-branches', r =>
        ok(r, [
            {
                id: 'A',
                name: 'Chi nhánh Thành phố Hồ Chí Minh · Đường Nguyễn Thị Minh Khai',
                timeZone: 'Asia/Ho_Chi_Minh',
            },
        ])
    )
    await page.goto('/')
    await expect(page.getByRole('combobox', { name: 'Branch', exact: true })).toContainText(
        'Chi nhánh Thành phố Hồ Chí Minh'
    )
    await page.getByRole('button', { name: 'Account', exact: true }).click()
    await page.getByRole('menuitem', { name: 'Tiếng Việt' }).click()
    await expect(page.getByRole('heading', { name: 'Tổng quan' })).toBeVisible()
    await expect(page.getByRole('combobox', { name: 'Chi nhánh', exact: true })).toContainText(
        'Chi nhánh Thành phố Hồ Chí Minh'
    )
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(360)
    const menu = page.getByRole('button', { name: 'Menu' })
    await menu.focus()
    await page.keyboard.press('Enter')
    await expect(page.getByRole('link', { name: 'Tổng quan' })).toBeVisible()
    await expect(page.getByRole('link', { name: 'Vai trò và quyền' })).toHaveCount(0)
    await page.keyboard.press('Escape')
    await page.getByRole('button', { name: 'Tài khoản', exact: true }).click()
    const account = page.getByRole('menu', { name: 'Tài khoản' })
    await expect(account.getByRole('menuitem', { name: 'Vai trò và quyền' })).toBeVisible()
    await expect(account.getByRole('menuitem', { name: 'Phân quyền' })).toBeVisible()
    await expect(account.getByRole('menuitem', { name: 'Tính năng' })).toHaveCount(0)
    await expect(account).toBeInViewport({ ratio: 1 })
})

test('shared branch menu supports keyboard selection and cancel', async ({ page }) => {
    await workspace(page)
    await page.goto('/')
    const branch = page.getByRole('combobox', { name: 'Branch', exact: true })
    await branch.focus()
    await page.keyboard.press('Enter')
    const menu = page.getByRole('listbox')
    await expect(menu).toBeVisible()
    await expect(menu.getByRole('option', { name: 'Branch A' })).toBeVisible()
    await page.keyboard.press('ArrowDown')
    await page.keyboard.press('Enter')
    await expect(branch).toHaveText('Branch A')
    await expect(branch).toBeFocused()
    await page.keyboard.press('Enter')
    await expect(menu.getByRole('option', { name: 'Branch A' })).toHaveAttribute('aria-selected', 'true')
    await page.keyboard.press('Escape')
    await expect(menu).toBeHidden()
    await expect(branch).toHaveText('Branch A')
})

test('account shows only current access and can be dismissed with Escape', async ({ page }) => {
    await workspace(page, ['customers.view'])
    await page.goto('/')
    await chooseOption(page, 'Branch', 'Branch A')
    await page.getByRole('button', { name: 'Account', exact: true }).click()
    await page.getByRole('menuitem', { name: 'Available actions' }).click()
    const dialog = page.getByRole('dialog', { name: 'Available actions' })
    await expect(dialog.getByText('View customers')).toBeVisible()
    await expect(dialog.getByText('Add customers')).toHaveCount(0)
    await page.keyboard.press('Escape')
    await expect(dialog).toBeHidden()
})
