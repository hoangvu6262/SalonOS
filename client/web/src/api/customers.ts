import { apiClient } from '@/api/client'
import { orgPath } from '@/api/access'
import type { ApiResponse } from '@/api/response'
export type EmployeeOption = { id: string; code: string; fullName: string }
type Contacts = { phone: string | null; email: string | null }
export type Customer = Contacts & {
    id: string
    code: string
    fullName: string
    acquisitionSourceId: string | null
    responsibleEmployees: EmployeeOption[]
}
export type Match = { outcome: 'none' | 'existing' | 'conflict'; matches: Customer[] }
type NewCustomer = Contacts & { fullName: string; acquisitionSourceId: string | null; responsibleEmployeeIds: string[] }
export function customerApi(org: string, branchId: string) {
    const root = orgPath(org) + '/customers'
    async function get<T>(suffix: string, signal: AbortSignal, search?: string) {
        return (await apiClient.get<ApiResponse<T>>(root + suffix, { params: { branchId, search }, signal })).data.data
    }
    return {
        list: (search: string, signal: AbortSignal) => get<Customer[]>('', signal, search || undefined),
        detail: (id: string, signal: AbortSignal) => get<Customer>('/' + encodeURIComponent(id), signal),
        employees: (signal: AbortSignal) => get<EmployeeOption[]>('/responsible-employees', signal),
        match: async (contacts: Contacts, signal: AbortSignal) =>
            (await apiClient.post<ApiResponse<Match>>(root + '/match', contacts, { params: { branchId }, signal })).data
                .data,
        create: (body: NewCustomer, signal: AbortSignal) =>
            apiClient.post(root, body, { params: { branchId }, signal }),
    }
}
export type CustomerApi = ReturnType<typeof customerApi>
