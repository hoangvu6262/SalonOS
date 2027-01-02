import { useCallback, useRef } from 'react'
import type { AppointmentsApi, AppointmentView } from '@/api/appointments'
import { listCatalog, type CatalogKind } from '@/api/catalogs'
import { useScopedRead } from '@/hooks/useScopedRead'

export function useBookingCatalog(organization: string, branchId: string, kind: CatalogKind, enabled: boolean) {
    const load = useCallback(
        (signal: AbortSignal) => listCatalog(organization, kind, { branchId }, '', signal),
        [organization, branchId, kind]
    )
    return useScopedRead([organization, branchId, kind].join('/'), enabled ? load : null)
}

export function useAppointmentWork(
    api: AppointmentsApi,
    appointment: AppointmentView | null,
    enabled: boolean,
    history = false
) {
    const id = appointment?.id
    const load = useCallback((signal: AbortSignal) => api.readWork(id!, history, signal), [api, id, history])
    const key = [appointment?.organizationId, appointment?.branchId, id, appointment?.version, history, enabled].join(
        '/'
    )
    const read = useScopedRead(key, enabled && id ? load : null)
    const data = enabled && !read.reloading && read.state.status === 'ready' ? read.state.data : undefined
    const current = data?.revisions[0]
    const pending = useRef<{ identity: string; requestId: string } | null>(null)
    function changeRequest(change: object) {
        if (!current) return {}
        const identity = JSON.stringify([key, current.revision, change])
        if (pending.current?.identity !== identity) pending.current = { identity, requestId: crypto.randomUUID() }
        return { requestId: pending.current.requestId, expectedRevision: current.revision }
    }
    return { ...read, data, current, changeRequest }
}
