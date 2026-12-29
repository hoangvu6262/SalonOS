import { Button, Chip, Paper, Stack, Typography } from '@mui/material'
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
                <Stack direction="row" spacing={1} alignItems="center">
                    <Typography variant="subtitle1" component="h2">
                        {copy.queue.title}
                    </Typography>
                    <Chip size="small" color="warning" label={copy.queue.count(items.length)} />
                </Stack>
                <Typography variant="body2" color="text.secondary">
                    {copy.queue.helper}
                </Typography>
            </div>
            <ul className="unassigned-queue__list">
                {items.map(item => (
                    <li key={item.id} className="unassigned-queue__item">
                        <div className="unassigned-queue__meta">
                            <strong>
                                {item.customerName} (#{item.customerCode})
                            </strong>
                            <Typography variant="body2" color="text.secondary">
                                {formatLocalRange(item.localStart, item.localServiceEnd, language)}
                                {item.services.length > 0 ? ` · ${item.services.map(s => s.name).join(', ')}` : ''}
                            </Typography>
                        </div>
                        <Stack direction="row" spacing={1}>
                            {canAssign ? (
                                <Button size="small" variant="contained" onClick={() => onAssignClick(item.id)}>
                                    {copy.actions.assignNow}
                                </Button>
                            ) : (
                                <Button size="small" variant="outlined" onClick={() => onOpenClick(item.id)}>
                                    {copy.actions.openEditor}
                                </Button>
                            )}
                        </Stack>
                    </li>
                ))}
            </ul>
        </Paper>
    )
}
