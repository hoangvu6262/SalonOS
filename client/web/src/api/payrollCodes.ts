import { apiClient } from '@/api/client'
import { orgPath, readOrg } from '@/api/access'
import type { ApiResponse } from '@/api/response'

export const employmentTypes = { fullTime: 'full_time', partTime: 'part_time' } as const
export const commissionModes = { none: 'none', fixed: 'fixed', percent: 'percent' } as const
export type EmploymentType = (typeof employmentTypes)[keyof typeof employmentTypes]
export type CommissionMode = (typeof commissionModes)[keyof typeof commissionModes]

export type RateInput = {
    effectiveFrom: string
    currency: string
    monthlyAmount: string | null
    hourlyAmount: string | null
    overtimeAmountPerHour: string | null
    commissionMode: CommissionMode
    commissionValue: string | null
}
export type Rate = RateInput & { id: string }
export type PayrollCode = {
    id: string
    code: string
    description: string
    employmentType: EmploymentType
    isActive: boolean
    version: number
    latestRate: Rate
}
export type NewPayrollCode = { code: string; description: string; employmentType: EmploymentType; rate: RateInput }

const codesPath = '/payroll-codes'
const codePath = (id: string) => codesPath + '/' + encodeURIComponent(id)
export const listPayrollCodes = (organization: string, search: string, signal: AbortSignal) =>
    readOrg<PayrollCode[]>(organization, codesPath + (search ? '?search=' + encodeURIComponent(search) : ''), signal)
export const readPayrollRates = (organization: string, id: string, signal: AbortSignal) =>
    readOrg<Rate[]>(organization, codePath(id) + '/revisions', signal)
export const createPayrollCode = (organization: string, body: NewPayrollCode) =>
    apiClient.post<ApiResponse<PayrollCode>>(orgPath(organization) + codesPath, body)
export const updatePayrollCode = (organization: string, code: PayrollCode, description: string) =>
    apiClient.put<ApiResponse<PayrollCode>>(orgPath(organization) + codePath(code.id), {
        description,
        expectedVersion: code.version,
    })
export const addPayrollRate = (organization: string, code: PayrollCode, rate: RateInput) =>
    apiClient.post<ApiResponse<PayrollCode>>(orgPath(organization) + codePath(code.id) + '/revisions', {
        rate,
        expectedVersion: code.version,
    })
export const retirePayrollCode = (organization: string, code: PayrollCode) =>
    apiClient.post<ApiResponse<PayrollCode>>(orgPath(organization) + codePath(code.id) + '/retire', {
        expectedVersion: code.version,
    })
