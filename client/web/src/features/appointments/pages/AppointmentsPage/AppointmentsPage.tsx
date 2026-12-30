import { useState } from 'react'
import { Button, CircularProgress, Stack, Typography } from '@mui/material'
import type { Access, Branch } from '@/api/access'
import { Toast } from '@/components/Toast/Toast'
import { can, grants } from '@/features/access/utils/capabilities'
import { AppointmentsCalendar } from '@/features/appointments/components/AppointmentsCalendar/AppointmentsCalendar'
import {
    AppointmentEditorModal,
    type EditorTarget,
} from '@/features/appointments/components/AppointmentEditorModal/AppointmentEditorModal'
import { AppointmentsFilterBar } from '@/features/appointments/components/AppointmentsFilterBar/AppointmentsFilterBar'
import { AppointmentsList } from '@/features/appointments/components/AppointmentsList/AppointmentsList'
import { UnassignedQueuePanel } from '@/features/appointments/components/UnassignedQueuePanel/UnassignedQueuePanel'
import { appointmentErrorMessage } from '@/features/appointments/utils/errorMessage'
import { useAppointmentsWorkspace } from '@/hooks/useAppointmentsWorkspace'
import { useLanguage } from '@/hooks/useLanguage'
import { appointmentMessages } from '@/locales/appointments'
import '@/assets/scss/AppointmentsPage.scss'

type Props = { organizationId: string; branch: Branch; access: Access }

export function AppointmentsPage({ organizationId, branch, access }: Props) {
    const { language } = useLanguage()
    const copy = appointmentMessages[language]

    const canViewBranch = can(access, grants.appointmentsViewOrg) || can(access, grants.appointmentsViewBranch)
    const canCreate = can(access, grants.appointmentsCreate)
    const canEdit = can(access, grants.appointmentsEdit)
    const canAssign = can(access, grants.appointmentsAssign)
    const canConfirm = can(access, grants.appointmentsConfirm)
    const canCancel = can(access, grants.appointmentsCancel)
    const canViewCustomers = can(access, grants.customersView)
    const canAddCustomer = can(access, grants.customersAdd)
    const canViewServices = can(access, grants.servicesView)

    const workspace = useAppointmentsWorkspace({
        organizationId,
        branchId: branch.id,
        branchTimeZone: branch.timeZone,
        canViewBranch,
        canViewCustomers,
        canViewServices,
    })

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
        workspace.listRead.state.status === 'ready'
            ? workspace.listRead.state.data
            : { items: [], page: workspace.page, pageSize: workspace.pageSize, totalCount: 0 }
    const unassignedItems = workspace.unassignedRead.state.status === 'ready' ? workspace.unassignedRead.state.data : []

    const queue = canViewBranch && (
        <UnassignedQueuePanel
            items={unassignedItems}
            canAssign={canAssign}
            onAssignClick={appointmentId => setEditor({ mode: 'view', appointmentId, initialSection: 'assign' })}
            onOpenClick={appointmentId => setEditor({ mode: 'view', appointmentId, initialSection: 'details' })}
        />
    )

    return (
        <section className="appointments-page">
            <header className="appointments-page__header">
                <div>
                    <Typography className="app-shell__page-heading" component="h1" variant="h4">
                        {copy.title}
                    </Typography>
                    <Typography variant="body2" color="text.secondary">
                        {copy.subtitle}
                    </Typography>
                </div>
                <Typography variant="caption" color="text.secondary" className="appointments-page__tz">
                    {copy.branchTimeNote(branch.timeZone)}
                </Typography>
            </header>

            {notice && (
                <Toast event={notice.id} severity={notice.severity}>
                    {notice.message}
                </Toast>
            )}

            <AppointmentsFilterBar
                viewMode={workspace.viewMode}
                onViewModeChange={workspace.setViewMode}
                filters={workspace.filters}
                onApplyFilters={workspace.updateFilters}
                onResetFilters={workspace.resetFilters}
                canViewBranch={canViewBranch}
                canCreate={canCreate}
                employees={workspace.employeeOptions}
                onNewAppointment={() => setEditor({ mode: 'create' })}
            />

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

            {workspace.viewMode === 'calendar' && !loadFailed && (
                <AppointmentsCalendar
                    queue={queue}
                    timeZone={branch.timeZone}
                    items={calendarItems}
                    fromDate={workspace.filters.fromDate}
                    toDate={workspace.filters.toDate}
                    canCreate={canCreate}
                    canEdit={canEdit}
                    api={workspace.api}
                    onRangeChange={(fromDate, toDate) => workspace.updateFilters({ fromDate, toDate })}
                    onSelectEvent={appointmentId =>
                        setEditor({ mode: 'view', appointmentId, initialSection: 'details' })
                    }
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
            )}

            {workspace.viewMode === 'list' && workspace.listRead.state.status === 'ready' && (
                <AppointmentsList
                    items={listData.items}
                    page={listData.page}
                    pageSize={listData.pageSize}
                    totalCount={listData.totalCount}
                    onPageChange={workspace.setPage}
                    onPageSizeChange={workspace.setPageSize}
                    onOpenAppointment={appointmentId =>
                        setEditor({ mode: 'view', appointmentId, initialSection: 'details' })
                    }
                />
            )}

            <AppointmentEditorModal
                open={!!editor}
                target={editor}
                organizationId={organizationId}
                branchId={branch.id}
                branchTimeZone={branch.timeZone}
                api={workspace.api}
                services={workspace.services}
                capabilities={{
                    canCreate,
                    canEdit,
                    canAssign,
                    canConfirm,
                    canCancel,
                    canViewCustomers,
                    canAddCustomer,
                }}
                onClose={() => setEditor(null)}
                onMutated={message => {
                    showNotice('success', message)
                    workspace.refresh()
                }}
            />
        </section>
    )
}
