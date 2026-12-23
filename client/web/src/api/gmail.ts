import type { RoutingEdit } from '@/features/gmail/schemas/routing'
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
const path = (org: string, row: Mailbox) => root(org) + '/' + encodeURIComponent(row.id)
export async function readInboxes(org: string, branchId: string | null, signal: AbortSignal) {
    return (await apiClient.get<ApiResponse<Inbox[]>>(root(org), { params: { branchId }, signal })).data.data
}
export type Mailbox = Pick<Inbox, 'id' | 'email' | 'branchId'>
export type RoutingMailbox = Mailbox & { configured: boolean }
export const bookingStatuses = ['Parsed', 'NeedsReview'] as const
export type ParsedBooking = {
    id: string
    status: (typeof bookingStatuses)[number]
    processedAt: string
    reference: string | null
    provider: string | null
    customerSource: string | null
    storeId: string | null
    salonName: string | null
    address: string | null
    branch: string | null
    requestedEmployee: string | null
    noPreference: boolean
    employee: string | null
    localStart: string | null
    durationMinutes: number | null
    service: string | null
    quoted: number | null
    points: number | null
    expected: number | null
    reason: string | null
}
type BookingPage = { items: ParsedBooking[]; hasMore: boolean }
export async function readBookingInboxes(org: string, branchId: string | null, signal: AbortSignal) {
    return (
        await apiClient.get<ApiResponse<Mailbox[]>>(root(org) + '/booking-inboxes', { params: { branchId }, signal })
    ).data.data
}
export async function readBookings(
    org: string,
    row: Mailbox,
    search: string,
    status: string,
    page: number,
    signal: AbortSignal
) {
    return (
        await apiClient.get<ApiResponse<BookingPage>>(path(org, row) + '/bookings', {
            params: { branchId: row.branchId, search: search || undefined, status: status || undefined, page },
            signal,
        })
    ).data.data
}
type RoutingOption = { id: string; name: string }
export type RoutingView = {
    edit: RoutingEdit
    providers: { code: string; name: string; available: boolean; productionVerified: boolean }[]
    customerSources: RoutingOption[]
    branches: RoutingOption[]
    employees: RoutingOption[]
    canSelectSources: boolean
    canSelectEmployees: boolean
    canSelectServices: boolean
    serviceOptions: Record<string, RoutingOption[]> | null
}
const routingPath = (org: string, row: RoutingMailbox) => root(org) + '/' + encodeURIComponent(row.id) + '/routing'
export async function readRoutingMailboxes(org: string, branchId: string | null, signal: AbortSignal) {
    return (
        await apiClient.get<ApiResponse<RoutingMailbox[]>>(root(org) + '/routing', { params: { branchId }, signal })
    ).data.data
}
export async function readRouting(org: string, row: RoutingMailbox, signal: AbortSignal) {
    return (
        await apiClient.get<ApiResponse<RoutingView>>(routingPath(org, row), {
            params: { branchId: row.branchId },
            signal,
        })
    ).data.data
}
export async function saveRouting(org: string, row: RoutingMailbox, edit: RoutingEdit, signal: AbortSignal) {
    return (
        await apiClient.put<ApiResponse<number>>(routingPath(org, row), edit, {
            params: { branchId: row.branchId },
            signal,
        })
    ).data.data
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
