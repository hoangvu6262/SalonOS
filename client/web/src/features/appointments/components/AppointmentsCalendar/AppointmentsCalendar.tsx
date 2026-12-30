import { type ReactNode, useState, useEffect, useMemo, useRef } from 'react'
import FullCalendar from '@fullcalendar/react'
import dayGridPlugin from '@fullcalendar/daygrid'
import timeGridPlugin from '@fullcalendar/timegrid'
import interactionPlugin from '@fullcalendar/interaction'
import type { DateSelectArg, DatesSetArg, EventClickArg, EventDropArg, EventInput } from '@fullcalendar/core'
import type { EventResizeDoneArg } from '@fullcalendar/interaction'
import MoreHorizRounded from '@mui/icons-material/MoreHorizRounded'
import { useMediaQuery, useTheme } from '@mui/material'
import type { AppointmentsApi, AppointmentSummary } from '@/api/appointments'
import { appointmentErrorMessage } from '@/features/appointments/utils/errorMessage'
import { useLanguage } from '@/hooks/useLanguage'
import { appointmentMessages } from '@/locales/appointments'
import {
    branchDate,
    fromCalendarDate,
    fromCalendarWallClock,
    shiftIsoDate,
    toCalendarWallClock,
} from '@/utils/branchDate'

type Props = {
    queue: ReactNode
    timeZone: string
    items: readonly AppointmentSummary[]
    fromDate: string
    toDate: string
    canCreate: boolean
    canEdit: boolean
    api: AppointmentsApi
    onRangeChange: (fromDate: string, toDate: string) => void
    onSelectEvent: (appointmentId: string) => void
    onSelectSlot: (date: string, startTime: string, endTime: string) => void
    onMoved: (message: string) => void
    onMoveError: (message: string) => void
}

export function AppointmentsCalendar({
    queue,
    timeZone,
    items,
    fromDate,
    toDate,
    canCreate,
    canEdit,
    api,
    onRangeChange,
    onSelectEvent,
    onSelectSlot,
    onMoved,
    onMoveError,
}: Props) {
    const { language } = useLanguage()
    const copy = appointmentMessages[language]
    const theme = useTheme()
    const compact = useMediaQuery(theme.breakpoints.down('md'))
    const today = branchDate(timeZone)
    const [anchor, setAnchor] = useState(fromDate)
    const calendarRef = useRef<FullCalendar | null>(null)
    const lastRangeRef = useRef(`${fromDate}|${toDate}`)

    useEffect(() => {
        const key = `${fromDate}|${toDate}`
        if (key === lastRangeRef.current) return
        lastRangeRef.current = key
        const calendarApi = calendarRef.current?.getApi()
        if (calendarApi) {
            calendarApi.gotoDate(`${fromDate}T00:00:00Z`)
        }
    }, [fromDate, toDate])

    const events = useMemo<EventInput[]>(
        () =>
            items.map(item => {
                const serviceText = item.services.map(s => s.name).join(', ')
                const staffLabel = item.employeeName ?? copy.table.unassigned
                return {
                    id: item.id,
                    title: `${item.customerName} · ${staffLabel}${serviceText ? ` (${serviceText})` : ''}`,
                    start: toCalendarWallClock(item.localStart),
                    end: toCalendarWallClock(item.localServiceEnd),
                    editable: canEdit && item.status !== 'cancelled',
                    startEditable: canEdit && item.status !== 'cancelled',
                    durationEditable: canEdit && item.status !== 'cancelled',
                    classNames: [`appointment-event--${item.status}`],
                    extendedProps: { version: item.version, status: item.status },
                }
            }),
        [items, canEdit, copy.table.unassigned]
    )

    function handleDatesSet(arg: DatesSetArg) {
        setAnchor(fromCalendarDate(arg.view.calendar.getDate()))
        const start = fromCalendarDate(arg.start)
        const endInclusive = shiftIsoDate(fromCalendarDate(arg.end), -1)
        const key = `${start}|${endInclusive}`
        if (key !== lastRangeRef.current) {
            lastRangeRef.current = key
            onRangeChange(start, endInclusive)
        }
    }

    function handleEventClick(arg: EventClickArg) {
        onSelectEvent(arg.event.id)
    }

    function handleSelect(arg: DateSelectArg) {
        if (!canCreate) return
        const startWall = fromCalendarWallClock(arg.start)
        const endWall = fromCalendarWallClock(arg.end)
        const [date, startTime] = startWall.split('T')
        const [endDate, endTime] = endWall.split('T')
        onSelectSlot(date, startTime || '10:00', endDate === date && endTime > startTime ? endTime : '')
    }

    async function handleMove(
        eventId: string,
        version: number,
        start: Date | null,
        end: Date | null,
        revert: () => void
    ) {
        if (!canEdit || !start) {
            revert()
            return
        }
        try {
            await api.move(eventId, {
                expectedVersion: version,
                localStart: `${fromCalendarWallClock(start)}:00`,
                localEnd: end ? `${fromCalendarWallClock(end)}:00` : null,
            })
            onMoved(copy.feedback.moved)
        } catch (err) {
            revert()
            onMoveError(appointmentErrorMessage(err, language))
        }
    }

    function handleDrop(info: EventDropArg) {
        const version = Number(info.event.extendedProps.version)
        void handleMove(info.event.id, version, info.event.start, info.event.end, info.revert)
    }

    function handleResize(info: EventResizeDoneArg) {
        const version = Number(info.event.extendedProps.version)
        void handleMove(info.event.id, version, info.event.start, info.event.end, info.revert)
    }

    const side = (
        <aside className="appointments-planner__side">
            <div className="appointments-mini">
                <FullCalendar
                    key={anchor}
                    plugins={[dayGridPlugin]}
                    initialView="dayGridMonth"
                    initialDate={anchor}
                    now={today}
                    timeZone="UTC"
                    locale={language}
                    firstDay={1}
                    height="auto"
                    headerToolbar={{ left: 'prev', center: 'title', right: 'next' }}
                    fixedWeekCount={false}
                    dayHeaderContent={({ date }) => copy.shortDays[date.getUTCDay()]}
                    dayCellContent={({ date, dayNumberText }) => {
                        const day = fromCalendarDate(date)
                        return (
                            <button
                                type="button"
                                aria-label={day}
                                aria-pressed={day >= fromDate && day <= toDate}
                                onClick={() => calendarRef.current?.getApi().gotoDate(day)}
                            >
                                {dayNumberText}
                            </button>
                        )
                    }}
                />
            </div>
            {queue}
        </aside>
    )
    return (
        <div className="appointments-planner">
            <div className="appointments-calendar" data-readonly={canEdit ? 'false' : 'true'}>
                <FullCalendar
                    ref={calendarRef}
                    plugins={[dayGridPlugin, timeGridPlugin, interactionPlugin]}
                    initialView={compact ? 'timeGridDay' : 'timeGridWeek'}
                    initialDate={`${fromDate}T00:00:00Z`}
                    timeZone="UTC"
                    locale={language === 'vi' ? 'vi' : 'en'}
                    firstDay={1}
                    allDaySlot={false}
                    slotMinTime="06:00:00"
                    slotMaxTime="24:00:00"
                    slotLabelFormat={{ hour: '2-digit', minute: '2-digit', hour12: false }}
                    eventTimeFormat={{ hour: '2-digit', minute: '2-digit', hour12: false }}
                    dayMaxEvents={3}
                    moreLinkContent={arg => (
                        <span className="appointments-calendar__more-link">
                            <MoreHorizRounded fontSize="inherit" />
                            <span>+{arg.num}</span>
                        </span>
                    )}
                    height="100%"
                    now={today}
                    scrollTime="08:00:00"
                    dayHeaderFormat={{ weekday: 'short', day: 'numeric' }}
                    views={{ dayGridMonth: { dayHeaderFormat: { weekday: 'short' } } }}
                    headerToolbar={{
                        left: 'prev,today,next',
                        center: 'title',
                        right: 'timeGridDay,timeGridWeek,dayGridMonth',
                    }}
                    buttonText={{
                        today: copy.views.today,
                        day: copy.views.day,
                        week: copy.views.week,
                        month: copy.views.month,
                    }}
                    selectable={canCreate}
                    editable={canEdit}
                    eventStartEditable={canEdit}
                    eventDurationEditable={canEdit}
                    events={events}
                    datesSet={handleDatesSet}
                    eventClick={handleEventClick}
                    select={handleSelect}
                    eventDrop={handleDrop}
                    eventResize={handleResize}
                />
            </div>
            {compact ? (
                <details className="appointments-planner__more">
                    <summary>
                        {copy.views.month} · {copy.queue.title}
                    </summary>
                    {side}
                </details>
            ) : (
                side
            )}
        </div>
    )
}
