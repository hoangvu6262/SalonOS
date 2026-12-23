import type { z } from 'zod'
import { apiClient } from '@/api/client'
import { orgPath, readOrg } from '@/api/access'
import type { ApiResponse } from '@/api/response'
import type { serviceEdit, offeringEdit, bufferEdit } from '@/features/services/schemas/service'
export type ServiceRow = Omit<z.infer<typeof serviceEdit>, 'expectedVersion'> & {
    id: string
    version: number
    offering: z.infer<typeof offeringEdit> | null
}
export type ServiceList = {
    items: ServiceRow[]
    organizationBuffer: number
    branchBuffer: number | null
    bufferVersion: number
}
const path = '/services'
const scope = (branch: string | null) => (branch ? '?branchId=' + encodeURIComponent(branch) : '')
export const readServices = (org: string, branch: string | null, signal: AbortSignal) =>
    readOrg<ServiceList>(org, path + scope(branch), signal)
export const saveService = (org: string, id: string | null, body: z.infer<typeof serviceEdit>) =>
    id
        ? apiClient.put<ApiResponse<ServiceRow>>(orgPath(org) + path + '/' + encodeURIComponent(id), body)
        : apiClient.post<ApiResponse<ServiceRow>>(orgPath(org) + path, body)
export const saveOffering = (org: string, id: string, branch: string, body: z.infer<typeof offeringEdit>) =>
    apiClient.put<ApiResponse<number>>(
        orgPath(org) + path + '/' + encodeURIComponent(id) + '/branches/' + encodeURIComponent(branch),
        body
    )
export const saveBuffer = (org: string, branch: string | null, body: z.infer<typeof bufferEdit>) =>
    apiClient.put<ApiResponse<number>>(orgPath(org) + path + '/buffer' + scope(branch), body)
