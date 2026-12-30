import WorkOutlineRounded from '@mui/icons-material/WorkOutlineRounded'
import PersonAddAltRounded from '@mui/icons-material/PersonAddAltRounded'
import ScheduleRounded from '@mui/icons-material/ScheduleRounded'
import SpaOutlined from '@mui/icons-material/SpaOutlined'
import { Button, Paper, Tooltip } from '@mui/material'
import type { AppointmentSummary } from '@/api/appointments'
import { useLanguage } from '@/hooks/useLanguage'
import { appointmentMessages } from '@/locales/appointments'
import { formatLocalRange } from '@/utils/branchDate'

type Props = {
    items: readonly AppointmentSummary[]
    canAssign: boolean
    onAssignClick: (appointmentId: string) => void
    onOpenClick: (appointmentId: string) => void
}

export function UnassignedQueuePanel({ items, canAssign, onAssignClick, onOpenClick }: Props) {
    const { language } = useLanguage()
    const copy = appointmentMessages[language]

    if (items.length === 0) return null

    return (
        <Paper variant="outlined" className="unassigned-queue" aria-label={copy.queue.title}>
            <div className="unassigned-queue__header">
                <Tooltip title={copy.queue.helper}>
                    <h2>
                        <WorkOutlineRounded fontSize="small" />
                        {copy.queue.title}
                    </h2>
                </Tooltip>
                <span aria-label={copy.queue.count(items.length)}>{items.length}</span>
            </div>
            <ul className="unassigned-queue__list">
                {items.map(item => (
                    <li key={item.id} className="unassigned-queue__item">
                        <div className="unassigned-queue__customer">
                            <strong>{item.customerName}</strong>
                            <span>#{item.customerCode}</span>
                        </div>
                        <div className="unassigned-queue__meta">
                            <ScheduleRounded fontSize="inherit" />
                            {formatLocalRange(item.localStart, item.localServiceEnd, language)}
                        </div>
                        {item.services.length > 0 && (
                            <div className="unassigned-queue__meta">
                                <SpaOutlined fontSize="inherit" />
                                {item.services.map(s => s.name).join(', ')}
                            </div>
                        )}
                        <Button
                            size="small"
                            variant={canAssign ? 'contained' : 'outlined'}
                            startIcon={canAssign ? <PersonAddAltRounded /> : undefined}
                            onClick={() => (canAssign ? onAssignClick(item.id) : onOpenClick(item.id))}
                        >
                            {canAssign ? copy.actions.assignNow : copy.actions.openEditor}
                        </Button>
                    </li>
                ))}
            </ul>
        </Paper>
    )
}
