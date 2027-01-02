import { useMediaQuery } from '@mui/material'
import { useCallback, useMemo, useReducer, useState } from 'react'
import { appointmentsApi, type AppointmentFilterQuery } from '@/api/appointments'
import { customerApi, type EmployeeOption } from '@/api/customers'
import { readServices } from '@/api/services'
import { useScopedRead } from '@/hooks/useScopedRead'
import { branchDate, branchWeekRange } from '@/utils/branchDate'

export type AppointmentsViewMode = 'calendar' | 'list'

export const UNASSIGNED_FILTER_VALUE = '__unassigned__'

export type AppointmentsFilterState = {
    fromDate: string
    toDate: string
    employeeFilter: string
    includeCancelled: boolean
}

const narrowCalendar = '(width < 1024px)'
function defaultRange(timeZone: string, day: boolean) {
    const { today, fromDate, toDate } = branchWeekRange(timeZone)
    return day ? { fromDate: today, toDate: today } : { fromDate, toDate }
}

type Params = {
    refreshToken?: unknown
    overview: boolean
    organizationId: string
    branchId: string
    branchTimeZone: string
    canViewBranch: boolean
    canViewCustomers: boolean
    canViewServices: boolean
}

export function useAppointmentsWorkspace({
    refreshToken,
    overview,
    organizationId,
    branchId,
    branchTimeZone,
    canViewBranch,
    canViewCustomers,
    canViewServices,
}: Params) {
    const compact = useMediaQuery(narrowCalendar)
    const [viewMode, setViewMode] = useState<AppointmentsViewMode>('calendar')
    const [filters, setFilters] = useState<AppointmentsFilterState>(() => ({
        ...defaultRange(branchTimeZone, overview || compact),
        employeeFilter: '',
        includeCancelled: false,
    }))
    const [page, setPage] = useState(1)
    const [pageSize, setPageSize] = useState(20)
    const [revision, bumpRevision] = useReducer((value: number) => value + 1, 0)

    const api = useMemo(() => appointmentsApi(organizationId, branchId), [organizationId, branchId])

    const today = overview ? branchDate(branchTimeZone) : undefined
    const queryFilter = useMemo<AppointmentFilterQuery>(
        () => ({
            fromDate: today ?? filters.fromDate,
            toDate: today ?? filters.toDate,
            employeeId:
                canViewBranch && filters.employeeFilter && filters.employeeFilter !== UNASSIGNED_FILTER_VALUE
                    ? filters.employeeFilter
                    : undefined,
            unassignedOnly: canViewBranch && filters.employeeFilter === UNASSIGNED_FILTER_VALUE,
            includeCancelled: filters.includeCancelled,
        }),
        [filters, canViewBranch, today]
    )

    const calendarKey = JSON.stringify(['appointments-calendar', organizationId, branchId, queryFilter, revision])
    const loadCalendar = useCallback((signal: AbortSignal) => api.calendar(queryFilter, signal), [api, queryFilter])
    const calendarRead = useScopedRead(calendarKey, viewMode === 'calendar' ? loadCalendar : null, refreshToken)

    const listKey = JSON.stringify([
        'appointments-list',
        organizationId,
        branchId,
        queryFilter,
        page,
        pageSize,
        revision,
    ])
    const loadList = useCallback(
        (signal: AbortSignal) => api.list(queryFilter, page, pageSize, signal),
        [api, queryFilter, page, pageSize]
    )
    const listRead = useScopedRead(listKey, viewMode === 'list' ? loadList : null)

    const unassignedKey = JSON.stringify([
        'appointments-unassigned',
        organizationId,
        branchId,
        canViewBranch,
        revision,
        filters.fromDate,
        filters.toDate,
    ])
    const loadUnassigned = useCallback(
        (signal: AbortSignal) =>
            canViewBranch && !overview ? api.unassigned(signal, filters.fromDate, filters.toDate) : Promise.resolve([]),
        [api, canViewBranch, filters.fromDate, filters.toDate, overview]
    )
    const unassignedRead = useScopedRead(unassignedKey, loadUnassigned)

    const employeesKey = JSON.stringify(['appointments-employees', organizationId, branchId, canViewCustomers])
    const loadEmployees = useCallback(
        async (signal: AbortSignal): Promise<EmployeeOption[]> => {
            if (overview || !canViewBranch || !canViewCustomers) return []
            return customerApi(organizationId, branchId).employees(signal)
        },
        [organizationId, branchId, canViewBranch, canViewCustomers, overview]
    )
    const employeesRead = useScopedRead(employeesKey, loadEmployees)

    const servicesKey = JSON.stringify(['appointments-services', organizationId, branchId, canViewServices])
    const loadServices = useCallback(
        async (signal: AbortSignal) => {
            if (!canViewServices) return []
            const res = await readServices(organizationId, branchId, signal)
            return res.items.filter(item => item.isActive && item.offering?.enabled)
        },
        [organizationId, branchId, canViewServices]
    )
    const servicesRead = useScopedRead(servicesKey, loadServices)

    const updateFilters = useCallback((next: Partial<AppointmentsFilterState>) => {
        setFilters(prev => {
            const merged = { ...prev, ...next }
            if (
                merged.fromDate === prev.fromDate &&
                merged.toDate === prev.toDate &&
                merged.employeeFilter === prev.employeeFilter &&
                merged.includeCancelled === prev.includeCancelled
            ) {
                return prev
            }
            return merged
        })
        setPage(1)
    }, [])

    const resetFilters = useCallback(() => {
        setFilters({ ...defaultRange(branchTimeZone, compact), employeeFilter: '', includeCancelled: false })
        setPage(1)
    }, [branchTimeZone, compact])

    const employeeOptions = useMemo(() => {
        const map = new Map<string, EmployeeOption>()
        if (employeesRead.state.status === 'ready') {
            for (const emp of employeesRead.state.data) {
                map.set(emp.id, emp)
            }
        }
        const calItems = calendarRead.state.status === 'ready' ? calendarRead.state.data.items : []
        const listItems = listRead.state.status === 'ready' ? listRead.state.data.items : []
        for (const item of [...calItems, ...listItems]) {
            if (item.employeeId && item.employeeName && !map.has(item.employeeId)) {
                map.set(item.employeeId, {
                    id: item.employeeId,
                    code: item.employeeCode ?? '',
                    fullName: item.employeeName,
                })
            }
        }
        return Array.from(map.values()).sort((a, b) => a.fullName.localeCompare(b.fullName))
    }, [employeesRead.state, calendarRead.state, listRead.state])

    return {
        api,
        viewMode,
        setViewMode,
        filters,
        updateFilters,
        resetFilters,
        page,
        setPage,
        pageSize,
        setPageSize: (size: number) => {
            setPageSize(size)
            setPage(1)
        },
        refresh: bumpRevision,
        calendarRead,
        listRead,
        unassignedRead,
        employeesRead,
        employeeOptions,
        servicesRead,
    }
}
