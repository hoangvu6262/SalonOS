import type { Access } from '@/api/access'
import { labels } from '@/locales/access'

export const grants = {
    appointmentsViewOwn: 'appointments_tasks.view_own',
    appointmentsViewBranch: 'appointments_tasks.view_branch',
    appointmentsViewOrg: 'appointments_tasks.view_organization',
    appointmentsCreate: 'appointments_tasks.create',
    appointmentsEdit: 'appointments_tasks.edit',
    appointmentsAssign: 'appointments_tasks.assign',
    appointmentsConfirm: 'appointments_tasks.confirm',
    appointmentsUpdateAssigned: 'appointments_tasks.update_assigned_task',
    appointmentsCancel: 'appointments_tasks.cancel',
    servicesView: 'services.view',
    servicesManage: 'services.manage',
    servicesManageBranch: 'services.manage_branch',
    availabilityOwn: 'availability.view_own',
    availabilityBranch: 'availability.view_branch',
    availabilityManage: 'availability.manage',
    gmail: 'gmail.configure_connections',
    gmailBookings: 'gmail.view_bookings',
    gmailRouting: 'gmail.manage_routing',
    notifications: 'notifications.read',
    customersView: 'customers.view',
    customersAdd: 'customers.add',
    catalogsView: 'catalogs.view',
    catalogsManage: 'catalogs.manage',
    roles: 'administration.manage_access',
    features: 'administration.manage_features',
    payrollCodes: 'payroll.manage_codes',
    employees: 'employees.view',
    employeeAdd: 'employees.add',
    employeeEdit: 'employees.edit',
    employeeCompensationView: 'employees.view_compensation',
    employeeCompensationEdit: 'employees.edit_compensation',
}
export function can(access: Access | undefined, code: string) {
    const [feature] = code.split('.')
    return !!access && access.enabledFeatures.includes(feature) && access.permissions.includes(code)
}

export function byFeature<T>(items: readonly T[], key: (item: T) => string) {
    return items.reduce<Record<string, T[]>>(
        (groups, item) => {
            const name = key(item)
            if (!Object.hasOwn(groups, name)) groups[name] = []
            groups[name].push(item)
            return groups
        },
        Object.create(null) as Record<string, T[]>
    )
}
export function available(org: Access, branch?: Access) {
    const current = branch ?? org
    return byFeature(
        current.permissions.filter(
            code =>
                Object.hasOwn(labels, code) &&
                can(
                    code.startsWith('administration.') ||
                        code === grants.payrollCodes ||
                        code === grants.catalogsManage ||
                        code.startsWith('employees.')
                        ? org
                        : current,
                    code
                )
        ),
        code => code.split('.')[0]
    )
}
