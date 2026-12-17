import type { Page, Route } from '@playwright/test'

export function ok(route: Route, data: unknown) {
    return route.fulfill({ json: { success: true, data } })
}
export async function workspace(
    page: Page,
    permissions: string[] = [],
    enabledFeatures = ['administration', 'customers']
) {
    page.on('pageerror', error => console.error(error.message))
    await page.addInitScript(() => localStorage.setItem('salonos.language', 'en'))
    await page.route('**/api/auth/session', r =>
        ok(r, {
            accountId: 'actor',
            email: 'admin@example.com',
            expiresAt: new Date(Date.now() + 3600000).toISOString(),
            organizations: [{ id: 'salon', name: 'Maison Lily', memberId: 'member' }],
        })
    )
    await page.route('**/api/v1/organizations/*/my-branches', r =>
        ok(
            r,
            ['A', 'B'].map(id => ({ id, name: 'Branch ' + id, timeZone: 'Asia/Ho_Chi_Minh' }))
        )
    )
    await page.route('**/api/v1/organizations/*/access*', r =>
        ok(r, {
            organizationId: 'salon',
            memberId: 'member',
            branchId: new URL(r.request().url()).searchParams.get('branchId'),
            enabledFeatures,
            permissions,
            sources: [],
        })
    )
}

export async function chooseOption(page: Page, label: string, option: string) {
    await page.getByRole('combobox', { name: label, exact: true }).click()
    await page.getByRole('option', { name: option, exact: true }).click()
}
