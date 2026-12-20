import { apiClient } from '@/api/client'
import type { ApiResponse } from '@/api/response'

export type InvitationContext = {
    maskedEmail: string
    employeeName: string
    organizationName: string
    expiresAt: string
}
const path = '/api/employee-invitations'
export const readEmployeeInvitation = async (token: string, signal: AbortSignal) =>
    (await apiClient.get<ApiResponse<InvitationContext>>(path, { params: { token }, signal })).data.data
export const acceptEmployeeInvitation = (token: string, password: string) =>
    apiClient.post<ApiResponse<{ accepted: boolean }>>(path + '/accept', { token, password })
