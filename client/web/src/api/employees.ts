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
    compensation: {
        payrollCodeId: string
        revisionId: string
        effectiveFrom: string
        travelAllowance: number
    }
}
export type CreatedEmployee = { employee: Employee; invitationToken: string }

const path = '/employees'
export const listEmployees = (organizationId: string, search: string, signal: AbortSignal) =>
    readOrg<Employee[]>(
        organizationId,
        path + (search ? '?search=' + encodeURIComponent(search) : ''),
        signal
    )
export const createEmployee = (organizationId: string, body: NewEmployee) =>
    apiClient.post<ApiResponse<CreatedEmployee>>(orgPath(organizationId) + path, body)
