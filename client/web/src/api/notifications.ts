import { orgPath } from '@/api/access'
import { apiClient } from '@/api/client'
import type { ApiResponse } from '@/api/response'

export type Notification = {
    id: string
    eventType: 'booking_candidate' | 'booking_review'
    createdAt: string
    readAt: string | null
}
export type NotificationPage = { unreadCount: number; items: Notification[] }

const root = (org: string) => orgPath(org) + '/notifications'
export async function readNotifications(org: string, branchId: string | null, signal: AbortSignal) {
    return (await apiClient.get<ApiResponse<NotificationPage>>(root(org), { params: { branchId }, signal })).data.data
}
export async function markNotificationRead(
    org: string,
    branchId: string | null,
    id: string | null,
    signal: AbortSignal
) {
    const path = id ? '/' + encodeURIComponent(id) + '/read' : '/read-all'
    return (await apiClient.post<ApiResponse<boolean>>(root(org) + path, {}, { params: { branchId }, signal })).data
        .data
}
