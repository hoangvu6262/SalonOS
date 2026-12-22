import { can, grants } from '@/features/access/utils/capabilities'
import type { Access } from '@/api/access'

export const routes = {
    overview: '#overview',
    roles: '#roles',
    assignments: '#assignments',
    features: '#features',
    payrollCodes: '#payroll-codes',
    employees: '#employees',
    gmail: '#gmail',
    customers: '#customers',
    catalogs: '#catalogs',
} as const
export function permitted(hash: string, org?: Access, branch?: Access) {
    if (!org || org.branchId !== null) return routes.overview
    if (
        hash === routes.customers &&
        branch?.branchId &&
        (can(branch, grants.customersView) || can(branch, grants.customersAdd))
    )
        return hash
    if (
        hash === routes.gmail &&
        [org, branch].some(a => can(a, grants.gmail) || can(a, grants.gmailRouting) || can(a, grants.gmailBookings))
    )
        return hash
    if (hash === routes.catalogs && (can(org, grants.catalogsManage) || can(branch ?? org, grants.catalogsView)))
        return hash
    if ((hash === routes.roles || hash === routes.assignments) && can(org, grants.roles)) return hash
    if (hash === routes.features && can(org, grants.features)) return hash
    if (hash === routes.payrollCodes && can(org, grants.payrollCodes)) return hash
    if (hash === routes.employees && can(org, grants.employees)) return hash
    return routes.overview
}
