import { apiClient } from '@/api/client'
import { orgPath, readOrg } from '@/api/access'
import type { ApiResponse } from '@/api/response'

export type EmployeeBranch = {
    id: string
    branchId: string
    branchName: string
    effectiveFrom: string
    effectiveTo: string | null
}
export type Employee = {
    id: string
    code: string
    fullName: string
    email: string
    phone: string
    startDate: string
    terminationDate: string | null
    version: number
    branches: EmployeeBranch[]
}
export type NewEmployee = {
    email: string
    fullName: string
    phone: string
    startDate: string
    branches: { branchId: string; effectiveFrom: string }[]
    compensation: { payrollCodeId: string; revisionId: string; effectiveFrom: string; travelAllowance: number }
}
export type CreatedEmployee = { employee: Employee; invitationToken: string }
export type EmployeeCompensation = {
    id: string
    payrollCodeId: string
    payrollCode: string
    employmentType: string
    revisionId: string
    currency: string
    monthlyAmount: number | null
    hourlyAmount: number | null
    effectiveFrom: string
    effectiveTo: string | null
    travelAllowance: number
}

const path = '/employees'
export const listEmployees = (organizationId: string, search: string, signal: AbortSignal) =>
    readOrg<Employee[]>(organizationId, path + (search ? '?search=' + encodeURIComponent(search) : ''), signal)
export const branchEmployees = (organizationId: string, branchId: string, effectiveOn: string, signal: AbortSignal) =>
    readOrg<Employee[]>(
        organizationId,
        path + '?' + new URLSearchParams({ branchId, effectiveOn, active: 'true' }),
        signal
    )
export const createEmployee = (organizationId: string, body: NewEmployee) =>
    apiClient.post<ApiResponse<CreatedEmployee>>(orgPath(organizationId) + path, body)
const employeePath = (id: string) => path + '/' + encodeURIComponent(id)
export const readEmployee = (organizationId: string, id: string, signal: AbortSignal) =>
    readOrg<Employee>(organizationId, employeePath(id), signal)
export const updateEmployee = (organizationId: string, employee: Employee, body: { fullName: string; phone: string }) =>
    apiClient.put<ApiResponse<Employee>>(orgPath(organizationId) + employeePath(employee.id), {
        ...body,
        expectedVersion: employee.version,
    })
export const changeEmployeeBranches = (
    organizationId: string,
    employee: Employee,
    body: { effectiveFrom: string; branchIds: string[]; advanceStartDate?: boolean }
) =>
    apiClient.post<ApiResponse<Employee>>(orgPath(organizationId) + employeePath(employee.id) + '/branches', {
        ...body,
        expectedVersion: employee.version,
    })
export const readEmployeeCompensation = (organizationId: string, id: string, signal: AbortSignal) =>
    readOrg<EmployeeCompensation[]>(organizationId, employeePath(id) + '/compensation', signal)
export const changeEmployeeCompensation = (
    organizationId: string,
    employee: Employee,
    body: { payrollCodeId: string; revisionId: string; effectiveFrom: string; travelAllowance: number }
) =>
    apiClient.post<ApiResponse<EmployeeCompensation>>(
        orgPath(organizationId) + employeePath(employee.id) + '/compensation',
        { ...body, expectedVersion: employee.version }
    )
export const terminateEmployee = (organizationId: string, employee: Employee, terminationDate: string) =>
    apiClient.post<ApiResponse<Employee>>(orgPath(organizationId) + employeePath(employee.id) + '/terminate', {
        terminationDate,
        expectedVersion: employee.version,
    })
export const resendEmployeeInvitation = (organizationId: string, id: string) =>
    apiClient.post<ApiResponse<{ invitationToken: string }>>(
        orgPath(organizationId) + employeePath(id) + '/invitation/resend'
    )
