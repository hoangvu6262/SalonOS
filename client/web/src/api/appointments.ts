import { apiClient } from '@/api/client'
import { orgPath } from '@/api/access'
import type { ApiResponse } from '@/api/response'

export type AppointmentStatus = 'pending_assignment' | 'pending_confirmation' | 'confirmed' | 'cancelled'

export type UnavailableReason = 'not_qualified' | 'outside_working_hours' | 'slot_conflict' | 'hold_conflict'

export type AppointmentServiceSummary = { id: string; name: string }

export type AppointmentEmployeeOption = { id: string; code: string; fullName: string }

export type UnavailableEmployeeOption = AppointmentEmployeeOption & { reason: UnavailableReason | string }

export type AppointmentSummary = {
    id: string
    customerId: string
    customerCode: string
    customerName: string
    employeeId: string | null
    employeeCode: string | null
    employeeName: string | null
    status: AppointmentStatus
    startAt: string
    serviceEndAt: string
    cleanupEndAt: string
    localStart: string
    localServiceEnd: string
    localCleanupEnd: string
    durationMinutes: number
    cleanupMinutes: number
    services: AppointmentServiceSummary[]
    notes: string | null
    version: number
}

export type AppointmentHistoryEntry = {
    id: string
    eventType: 'created' | 'rescheduled' | 'assigned' | 'confirmed' | 'cancelled' | string
    actorMemberId: string
    occurredAt: string
    reason: string | null
    previousStatus: AppointmentStatus | null
    newStatus: AppointmentStatus
    previousEmployeeId: string | null
    newEmployeeId: string | null
    previousStartAt: string | null
    newStartAt: string
}

export type WorkLine = { methodId: string; amount: string }
export type WorkInput = {
    requestId: string
    expectedVersion: number
    expectedRevision: number | null
    bookingSourceId: string
    currency: string
    points: string
    discount: string
    notes: string
    payments: WorkLine[]
}
export type WorkReceipt = { revision: number }
export type WorkRevision = WorkReceipt & {
    appointmentVersion: number
    employeeId: string
    actorMemberId: string
    submittedAt: string
    startAt: string
    serviceEndAt: string
    currency: string
    points: string
    discount: string
    notes: string | null
    source: { id: string; name: string; currency: string | null; fixedFee: string; percentage: string }
    payments: (WorkLine & { methodName: string; methodPercentage: string })[]
    paid: string
    sampleGross: string
}
export type WorkResult = { canManage: boolean; revisions: WorkRevision[] }
type WorkChange = { requestId?: string; expectedRevision?: number }

export type AppointmentView = {
    bookingSourceId?: string | null
    id: string
    organizationId: string
    branchId: string
    customerId: string
    employeeId: string | null
    status: AppointmentStatus
    startAt: string
    serviceEndAt: string
    cleanupEndAt: string
    durationMinutes: number
    cleanupMinutes: number
    notes: string | null
    requestId: string
    createdByMemberId: string
    createdAt: string
    updatedAt: string
    version: number
    serviceIds: string[]
    history: AppointmentHistoryEntry[]
    customerCode: string
    customerName: string
    employeeCode: string | null
    employeeName: string | null
    services: AppointmentServiceSummary[] | null
    localStart: string
    localServiceEnd: string
    localCleanupEnd: string
    branchTimeZone: string
}

export type PagedAppointmentsResult = {
    items: AppointmentSummary[]
    page: number
    pageSize: number
    totalCount: number
    branchTimeZone: string
}

export type CalendarAppointmentsResult = { items: AppointmentSummary[]; branchTimeZone: string }

export type CheckAppointmentRequest = {
    localStart: string
    localEnd?: string | null
    serviceIds: string[]
    employeeId?: string | null
    excludeAppointmentId?: string | null
}

export type CheckAppointmentResult = {
    eligibleEmployees: AppointmentEmployeeOption[]
    hasUnassignedPlace: boolean
    window: { startUtc: string; serviceEndUtc: string; cleanupEndUtc: string }
    unavailableEmployees?: UnavailableEmployeeOption[] | null
}

export type CreateAppointmentRequest = {
    bookingSourceId?: string | null
    requestId: string
    customerId?: string | null
    customer?: { fullName: string; phone: string | null; email: string | null } | null
    employeeId?: string | null
    localStart: string
    localEnd?: string | null
    serviceIds: string[]
    confirm: boolean
    notes?: string | null
}

export type MoveAppointmentRequest = WorkChange & {
    expectedVersion: number
    localStart: string
    localEnd?: string | null
    serviceIds?: string[] | null
}

export type AssignAppointmentRequest = WorkChange & { expectedVersion: number; employeeId: string; confirm: boolean }

export type AppointmentFilterQuery = {
    fromDate: string
    toDate: string
    employeeId?: string
    unassignedOnly?: boolean
    includeCancelled?: boolean
}

export function appointmentsApi(organizationId: string, branchId: string) {
    const base = `${orgPath(organizationId)}/branches/${encodeURIComponent(branchId)}/appointments`

    function buildFilterParams(filter: AppointmentFilterQuery) {
        return {
            fromDate: filter.fromDate,
            toDate: filter.toDate,
            employeeId: filter.employeeId || undefined,
            unassignedOnly: filter.unassignedOnly ? true : undefined,
            includeCancelled: filter.includeCancelled ? true : undefined,
        }
    }

    const workPath = (id: string) => base + '/' + encodeURIComponent(id) + '/work'
    const workCalls = {
        readWork: async (id: string, history: boolean, signal: AbortSignal) =>
            (await apiClient.get<ApiResponse<WorkResult>>(workPath(id) + (history ? '/history' : ''), { signal })).data
                .data,
        saveWork: async (id: string, body: WorkInput) =>
            (
                await apiClient.post<ApiResponse<WorkReceipt>>(
                    workPath(id) + (body.expectedRevision === null ? '' : '/revisions'),
                    body
                )
            ).data.data,
    }

    return {
        ...workCalls,
        list: async (filter: AppointmentFilterQuery, page: number, pageSize: number, signal: AbortSignal) =>
            (
                await apiClient.get<ApiResponse<PagedAppointmentsResult>>(base, {
                    params: { ...buildFilterParams(filter), page, pageSize },
                    signal,
                })
            ).data.data,

        calendar: async (filter: AppointmentFilterQuery, signal: AbortSignal) =>
            (
                await apiClient.get<ApiResponse<CalendarAppointmentsResult>>(`${base}/calendar`, {
                    params: buildFilterParams(filter),
                    signal,
                })
            ).data.data,

        unassigned: async (signal: AbortSignal, fromDate?: string, toDate?: string) =>
            (
                await apiClient.get<ApiResponse<AppointmentSummary[]>>(`${base}/unassigned`, {
                    params: fromDate && toDate ? { fromDate, toDate } : undefined,
                    signal,
                })
            ).data.data,

        get: async (id: string, signal: AbortSignal) =>
            (await apiClient.get<ApiResponse<AppointmentView>>(`${base}/${encodeURIComponent(id)}`, { signal })).data
                .data,

        check: async (body: CheckAppointmentRequest, signal: AbortSignal) =>
            (await apiClient.post<ApiResponse<CheckAppointmentResult>>(`${base}/check`, body, { signal })).data.data,

        create: async (body: CreateAppointmentRequest) =>
            (await apiClient.post<ApiResponse<AppointmentView>>(base, body)).data.data,

        move: async (id: string, body: MoveAppointmentRequest) =>
            (await apiClient.post<ApiResponse<AppointmentView>>(`${base}/${encodeURIComponent(id)}/move`, body)).data
                .data,

        assign: async (id: string, body: AssignAppointmentRequest) =>
            (await apiClient.post<ApiResponse<AppointmentView>>(`${base}/${encodeURIComponent(id)}/assign`, body)).data
                .data,

        confirm: async (id: string, expectedVersion: number) =>
            (
                await apiClient.post<ApiResponse<AppointmentView>>(`${base}/${encodeURIComponent(id)}/confirm`, {
                    expectedVersion,
                })
            ).data.data,

        cancel: async (id: string, expectedVersion: number, reason: string | null) =>
            (
                await apiClient.post<ApiResponse<AppointmentView>>(`${base}/${encodeURIComponent(id)}/cancel`, {
                    expectedVersion,
                    reason,
                })
            ).data.data,
    }
}

export type AppointmentsApi = ReturnType<typeof appointmentsApi>
