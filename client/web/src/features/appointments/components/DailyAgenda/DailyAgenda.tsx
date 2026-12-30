import { useState } from 'react'
import { Button, Chip } from '@mui/material'
import AddRounded from '@mui/icons-material/AddRounded'
import CalendarMonthOutlined from '@mui/icons-material/CalendarMonthOutlined'
import ArrowForwardRounded from '@mui/icons-material/ArrowForwardRounded'
import ChevronRightRounded from '@mui/icons-material/ChevronRightRounded'
import type { AppointmentSummary } from '@/api/appointments'
import { statusColor } from '@/features/appointments/utils/statusColor'
import { useLanguage } from '@/hooks/useLanguage'
import { appointmentMessages } from '@/locales/appointments'
import { workspaceMessages } from '@/locales/workspace'
import type { Language } from '@/locales/languages'
import { routes } from '@/routes/workspace'
import { formatLocalRange, splitLocalDateTime } from '@/utils/branchDate'

type Props = {
    items: readonly AppointmentSummary[]
    canCreate: boolean
    onCreate: () => void
    onOpen: (item: AppointmentSummary) => void
}

const views = ['all', 'pending_assignment', 'pending_confirmation', 'confirmed'] as const

function timeRange(item: AppointmentSummary, language: Language) {
    const start = splitLocalDateTime(item.localStart)
    const end = splitLocalDateTime(item.localServiceEnd)
    return start.date === end.date
        ? start.time + '–' + end.time
        : formatLocalRange(item.localStart, item.localServiceEnd, language)
}

export function DailyAgenda({ items, canCreate, onCreate, onOpen }: Props) {
    const { language } = useLanguage()
    const copy = workspaceMessages[language]
    const booking = appointmentMessages[language]
    const [filter, setFilter] = useState<(typeof views)[number]>('all')
    const visible = items
        .filter(item => filter === 'all' || item.status === filter)
        .sort((a, b) => a.localStart.localeCompare(b.localStart))
    return (
        <>
            <header className="daily-agenda__heading">
                <h2>{copy.today}</h2>
                {canCreate && (
                    <Button onClick={onCreate} variant="contained" startIcon={<AddRounded />}>
                        {booking.actions.newAppointment}
                    </Button>
                )}
            </header>
            <div role="group" className="daily-agenda__filters" aria-label={booking.table.status}>
                {views.map(status => (
                    <button
                        key={status}
                        type="button"
                        aria-pressed={filter === status}
                        onClick={() => setFilter(status)}
                    >
                        {status === 'all' ? copy.all : booking.statuses[status]}
                        <strong>
                            {status === 'all' ? items.length : items.filter(item => item.status === status).length}
                        </strong>
                    </button>
                ))}
            </div>
            {visible.length === 0 ? (
                <div className="overview-empty" role="status">
                    <CalendarMonthOutlined />
                    {items.length ? copy.noMatches : copy.emptyDay}
                </div>
            ) : (
                <ul>
                    {visible.map(item => (
                        <li key={item.id}>
                            <button className="daily-agenda__entry" type="button" onClick={() => onOpen(item)}>
                                <strong>{timeRange(item, language)}</strong>
                                <span>
                                    <b>{item.customerName}</b>
                                    <small>{item.services.map(s => s.name).join(', ')}</small>
                                </span>
                                <span>{item.employeeName ?? booking.table.unassigned}</span>
                                <Chip
                                    component="span"
                                    size="small"
                                    variant="outlined"
                                    color={statusColor(item.status)}
                                    label={booking.statuses[item.status]}
                                />
                                <ChevronRightRounded fontSize="small" />
                            </button>
                        </li>
                    ))}
                </ul>
            )}
            <Button className="overview-link" endIcon={<ArrowForwardRounded />} href={routes.appointments}>
                {copy.openCalendar}
            </Button>
        </>
    )
}
