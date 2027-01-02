import AddRounded from '@mui/icons-material/AddRounded'
import { AppointmentReadStatus } from '@/features/appointments/components/AppointmentReadStatus/AppointmentReadStatus'
import { DailyAgenda } from '@/features/appointments/components/DailyAgenda/DailyAgenda'
import { lazy, Suspense, useState } from 'react'
import { Button, CircularProgress, Stack, Typography } from '@mui/material'
import type { Access, Branch } from '@/api/access'
import { Toast } from '@/components/Toast/Toast'
import { can, grants } from '@/features/access/utils/capabilities'
import {
    AppointmentEditorModal,
    type EditorTarget,
} from '@/features/appointments/components/AppointmentEditorModal/AppointmentEditorModal'
import type { CalendarPosition } from '@/features/appointments/components/AppointmentsCalendar/AppointmentsCalendar'
import { AppointmentsFilterBar } from '@/features/appointments/components/AppointmentsFilterBar/AppointmentsFilterBar'
import { AppointmentsList } from '@/features/appointments/components/AppointmentsList/AppointmentsList'
import { UnassignedQueuePanel } from '@/features/appointments/components/UnassignedQueuePanel/UnassignedQueuePanel'
import { appointmentErrorMessage } from '@/features/appointments/utils/errorMessage'
import { useAppointmentsWorkspace } from '@/hooks/useAppointmentsWorkspace'
import { useLanguage } from '@/hooks/useLanguage'
import { appointmentMessages } from '@/locales/appointments'
import '@/assets/scss/AppointmentsPage.scss'

const AppointmentsCalendar = lazy(
    () => import('@/features/appointments/components/AppointmentsCalendar/AppointmentsCalendar')
)

type Props = { organizationId: string; branch: Branch; access: Access; overview?: boolean; refreshToken?: unknown }

export function AppointmentsPage({ organizationId, branch, access, overview = false, refreshToken }: Props) {
    const { language } = useLanguage()
    const copy = appointmentMessages[language]

    const canViewBranch = can(access, grants.appointmentsViewOrg) || can(access, grants.appointmentsViewBranch)
    const canEdit = can(access, grants.appointmentsEdit)
    const canAssign = can(access, grants.appointmentsAssign)
    const canConfirm = can(access, grants.appointmentsConfirm)
    const canCancel = can(access, grants.appointmentsCancel)
    const canViewCustomers = can(access, grants.customersView)
    const canCreate = canViewCustomers && can(access, grants.appointmentsCreate)
    const canAddCustomer = can(access, grants.customersAdd)
    const canViewServices = can(access, grants.servicesView)

    const workspace = useAppointmentsWorkspace({
        overview,
        refreshToken,
        organizationId,
        branchId: branch.id,
        branchTimeZone: branch.timeZone,
        canViewBranch,
        canViewCustomers,
        canViewServices,
    })

    const [calendarPosition, setCalendarPosition] = useState<CalendarPosition>()
    const [editor, setEditor] = useState<EditorTarget | null>(null)
    const [notice, setNotice] = useState<{ id: number; severity: 'success' | 'error'; message: string } | null>(null)

    function showNotice(severity: 'success' | 'error', message: string) {
        setNotice({ id: Date.now() + Math.random(), severity, message })
    }

    const activeRead = workspace.viewMode === 'calendar' ? workspace.calendarRead : workspace.listRead
    const loadError = activeRead.state.status === 'failed' ? activeRead.state.error : null
    const loadFailed = activeRead.state.status === 'failed'

    const calendarItems = workspace.calendarRead.state.status === 'ready' ? workspace.calendarRead.state.data.items : []
    const listData =
        workspace.listRead.state.status === 'ready' && workspace.listRead.state.data
            ? workspace.listRead.state.data
            : { items: [], page: workspace.page, pageSize: workspace.pageSize, totalCount: 0 }
    const unassignedItems = workspace.unassignedRead.state.status === 'ready' ? workspace.unassignedRead.state.data : []

    const openAppointment = (appointmentId: string) => setEditor({ mode: 'view', appointmentId })
    const queue = canViewBranch && workspace.unassignedRead.state.status === 'ready' && (
        <UnassignedQueuePanel items={unassignedItems} canAssign={canAssign} onOpenClick={openAppointment} />
    )

    return (
        <section className={overview ? 'daily-agenda' : 'appointments-page'}>
            {!overview && (
                <header className="appointments-page__header app-shell__page-heading">
                    <div>
                        <Typography className="app-shell__title" component="h1" variant="h4">
                            {copy.title}
                        </Typography>
                        <Typography variant="body2" color="text.secondary">
                            {copy.branchTimeNote(branch.timeZone)}
                        </Typography>
                    </div>
                    {canCreate && (
                        <Button
                            variant="contained"
                            startIcon={<AddRounded />}
                            onClick={() => setEditor({ mode: 'create' })}
                        >
                            {copy.actions.newAppointment}
                        </Button>
                    )}
                </header>
            )}

            {notice && (
                <Toast event={notice.id} severity={notice.severity}>
                    {notice.message}
                </Toast>
            )}

            {!overview && (
                <AppointmentsFilterBar
                    viewMode={workspace.viewMode}
                    onViewModeChange={workspace.setViewMode}
                    filters={workspace.filters}
                    onApplyFilters={workspace.updateFilters}
                    onResetFilters={workspace.resetFilters}
                    canViewBranch={canViewBranch}
                    employees={workspace.employeeOptions}
                />
            )}

            {workspace.employeesRead.state.status === 'failed' && (
                <AppointmentReadStatus
                    read={workspace.employeesRead}
                    label={copy.filters.employee}
                    failure={copy.reads.employeesFailed}
                />
            )}
            {!overview && canViewBranch && (
                <AppointmentReadStatus
                    read={workspace.unassignedRead}
                    label={copy.queue.title}
                    failure={copy.reads.queueFailed}
                />
            )}
            {workspace.viewMode === 'list' && queue}

            {loadFailed && (
                <Toast
                    keepMessage
                    severity="error"
                    action={
                        <Button size="small" onClick={activeRead.retry}>
                            {copy.actions.refresh}
                        </Button>
                    }
                >
                    {appointmentErrorMessage(loadError, language)}
                </Toast>
            )}

            {activeRead.state.status === 'loading' && (
                <Stack alignItems="center" py={4} role="status">
                    <CircularProgress size={28} />
                </Stack>
            )}

            {overview && activeRead.state.status === 'ready' && (
                <DailyAgenda
                    items={calendarItems}
                    canCreate={canCreate}
                    onCreate={() => setEditor({ mode: 'create' })}
                    onOpen={item => openAppointment(item.id)}
                />
            )}
            {!overview && workspace.viewMode === 'calendar' && !loadFailed && (
                <Suspense fallback={<CircularProgress size={28} />}>
                    <AppointmentsCalendar
                        queueCount={unassignedItems.length}
                        queue={queue}
                        timeZone={branch.timeZone}
                        items={calendarItems}
                        fromDate={workspace.filters.fromDate}
                        toDate={workspace.filters.toDate}
                        canCreate={canCreate}
                        canEdit={canEdit}
                        api={workspace.api}
                        position={calendarPosition}
                        onRangeChange={position => {
                            setCalendarPosition(position)
                            workspace.updateFilters({ fromDate: position.fromDate, toDate: position.toDate })
                        }}
                        onSelectEvent={openAppointment}
                        onSelectSlot={(date, startTime, endTime) =>
                            setEditor({
                                mode: 'create',
                                initialDate: date,
                                initialStartTime: startTime,
                                initialEndTime: endTime,
                            })
                        }
                        onMoved={message => {
                            showNotice('success', message)
                            workspace.refresh()
                        }}
                        onMoveError={message => {
                            showNotice('error', message)
                        }}
                    />
                </Suspense>
            )}

            {workspace.viewMode === 'list' && workspace.listRead.state.status === 'ready' && (
                <AppointmentsList
                    items={listData.items}
                    page={listData.page}
                    pageSize={listData.pageSize}
                    totalCount={listData.totalCount}
                    onPageChange={workspace.setPage}
                    onPageSizeChange={workspace.setPageSize}
                    onOpenAppointment={openAppointment}
                />
            )}

            <AppointmentEditorModal
                open={!!editor}
                target={editor}
                organizationId={organizationId}
                branchId={branch.id}
                branchTimeZone={branch.timeZone}
                api={workspace.api}
                servicesRead={workspace.servicesRead}
                capabilities={{
                    canCreate,
                    canEdit,
                    canAssign,
                    canConfirm,
                    canCancel,
                    canViewCustomers,
                    canAddCustomer,
                    canReadCatalogs: can(access, grants.catalogsView),
                    canSubmitWork: can(access, grants.catalogsView) && can(access, grants.appointmentsUpdateAssigned),
                }}
                onClose={() => setEditor(null)}
                onReconciled={openAppointment}
                onMutated={message => {
                    showNotice('success', message)
                    workspace.refresh()
                }}
            />
        </section>
    )
}
