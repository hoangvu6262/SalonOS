import { Button, Chip, Paper, TablePagination, Typography } from '@mui/material'
import type { AppointmentStatus, AppointmentSummary } from '@/api/appointments'
import { AdminTable } from '@/components/AdminTable/AdminTable'
import { useLanguage } from '@/hooks/useLanguage'
import { appointmentMessages } from '@/locales/appointments'
import { formatLocalRange } from '@/utils/branchDate'

type Props = {
    items: readonly AppointmentSummary[]
    page: number
    pageSize: number
    totalCount: number
    onPageChange: (page: number) => void
    onPageSizeChange: (pageSize: number) => void
    onOpenAppointment: (appointmentId: string) => void
}

function statusColor(status: AppointmentStatus): 'default' | 'warning' | 'info' | 'success' {
    switch (status) {
        case 'pending_assignment':
            return 'warning'
        case 'pending_confirmation':
            return 'info'
        case 'confirmed':
            return 'success'
        case 'cancelled':
            return 'default'
    }
}

export function AppointmentsList({
    items,
    page,
    pageSize,
    totalCount,
    onPageChange,
    onPageSizeChange,
    onOpenAppointment,
}: Props) {
    const { language } = useLanguage()
    const copy = appointmentMessages[language]

    if (items.length === 0) {
        return (
            <Paper variant="outlined" className="appointments-list__empty">
                <Typography color="text.secondary">{copy.table.empty}</Typography>
            </Paper>
        )
    }

    const columns = [
        {
            key: 'time',
            label: copy.table.time,
            render: (row: AppointmentSummary) => formatLocalRange(row.localStart, row.localServiceEnd, language),
        },
        {
            key: 'customer',
            label: copy.table.customer,
            render: (row: AppointmentSummary) => `${row.customerName} (#${row.customerCode})`,
        },
        {
            key: 'services',
            label: copy.table.services,
            render: (row: AppointmentSummary) => row.services.map(s => s.name).join(', '),
        },
        {
            key: 'employee',
            label: copy.table.employee,
            render: (row: AppointmentSummary) =>
                row.employeeName ? `${row.employeeName} (${row.employeeCode ?? ''})` : copy.table.unassigned,
        },
        {
            key: 'status',
            label: copy.table.status,
            render: (row: AppointmentSummary) => (
                <Chip size="small" color={statusColor(row.status)} label={copy.statuses[row.status]} />
            ),
        },
        {
            key: 'actions',
            label: copy.table.actions,
            actions: true,
            render: (row: AppointmentSummary) => (
                <Button size="small" variant="outlined" onClick={() => onOpenAppointment(row.id)}>
                    {copy.actions.openEditor}
                </Button>
            ),
        },
    ] as const

    return (
        <div className="appointments-list">
            <AdminTable label={copy.table.label} columns={columns} rows={items} rowKey={row => row.id} />
            <TablePagination
                component="div"
                count={totalCount}
                page={Math.max(0, page - 1)}
                onPageChange={(_, nextPage) => onPageChange(nextPage + 1)}
                rowsPerPage={pageSize}
                onRowsPerPageChange={event => onPageSizeChange(Number(event.target.value))}
                rowsPerPageOptions={[10, 20, 50]}
                labelRowsPerPage={copy.table.rowsPerPage}
            />
        </div>
    )
}
