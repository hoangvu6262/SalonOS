import { orgPath } from '@/api/access'
import { apiClient } from '@/api/client'
import type { ApiResponse } from '@/api/response'

export const statuses = ['Active', 'Disabled', 'ReconnectRequired', 'Disconnected'] as const
export type Inbox = {
    id: string
    branchId: string | null
    email: string
    status: (typeof statuses)[number]
    version: number
    lastSuccess: string | null
    failure: string | null
    busy: boolean
    startDate: string
}
export type Run = {
    id: string
    manual: boolean
    status: 'Queued' | 'Running' | 'Completed' | 'Failed' | 'Stopped'
    queuedAt: string
    finishedAt: string | null
    scanned: number
    parsed: number
    review: number
    ignored: number
    failed: number
    failure: string | null
}
export type Action = 'enable' | 'disable' | 'disconnect' | 'reconnect' | 'sync'
export const resultKey = 'salonos.gmail.result'
const root = (org: string) => orgPath(org) + '/gmail-connections'
const path = (org: string, row: Inbox) => root(org) + '/' + encodeURIComponent(row.id)
export async function readInboxes(org: string, branchId: string | null, signal: AbortSignal) {
    return (await apiClient.get<ApiResponse<Inbox[]>>(root(org), { params: { branchId }, signal })).data.data
}
export async function readRuns(org: string, row: Inbox, signal: AbortSignal) {
    return (
        await apiClient.get<ApiResponse<Run[]>>(path(org, row) + '/sync-runs', {
            params: { branchId: row.branchId },
            signal,
        })
    ).data.data
}
export async function authorize(org: string, branchId: string | null, startDate: string, signal: AbortSignal) {
    return (
        await apiClient.post<ApiResponse<string>>(
            root(org) + '/authorize',
            { startDate },
            { params: { branchId }, signal }
        )
    ).data.data
}
export async function changeInbox(org: string, row: Inbox, action: Action, signal: AbortSignal) {
    return (
        await apiClient.post<ApiResponse<string | boolean>>(
            path(org, row) + '/' + action,
            { version: row.version },
            { params: { branchId: row.branchId }, signal }
        )
    ).data.data
}

// Restore only a selection hint. The workspace resolves it against freshly authorized lists.
const returnOrg = 'salonos.gmail.organization'
const returnBranch = 'salonos.gmail.branch'
export function rememberGmailScope(org: string, branch: string | null) {
    sessionStorage.setItem(returnOrg, org)
    sessionStorage.setItem(returnBranch, branch ?? '')
}
export function gmailReturnOrg() {
    return sessionStorage.getItem(resultKey) ? (sessionStorage.getItem(returnOrg) ?? '') : ''
}
export function gmailReturnBranch(org: string) {
    return gmailReturnOrg() === org ? (sessionStorage.getItem(returnBranch) ?? '') : ''
}
export function clearGmailReturn() {
    for (const key of [resultKey, returnOrg, returnBranch]) sessionStorage.removeItem(key)
}
