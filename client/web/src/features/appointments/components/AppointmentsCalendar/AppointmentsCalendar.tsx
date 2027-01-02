import { type ReactNode, useEffect, useMemo, useRef } from 'react'
import FullCalendar from '@fullcalendar/react'
import viLocale from '@fullcalendar/core/locales/vi'
import dayGridPlugin from '@fullcalendar/daygrid'
import timeGridPlugin from '@fullcalendar/timegrid'
import interactionPlugin from '@fullcalendar/interaction'
import type { DateSelectArg, DatesSetArg, EventClickArg, EventDropArg, EventInput } from '@fullcalendar/core'
import type { EventResizeDoneArg } from '@fullcalendar/interaction'
import MoreHorizRounded from '@mui/icons-material/MoreHorizRounded'
import { useMediaQuery } from '@mui/material'
import type { AppointmentsApi, AppointmentSummary } from '@/api/appointments'
import { appointmentErrorMessage, extractErrorCode } from '@/features/appointments/utils/errorMessage'
import { useLanguage } from '@/hooks/useLanguage'
import { appointmentMessages } from '@/locales/appointments'
import {
    branchDate,
    formatLocalRange,
    fromCalendarDate,
    fromCalendarWallClock,
    shiftIsoDate,
    toCalendarWallClock,
} from '@/utils/branchDate'

export type CalendarPosition = { view: string; anchor: string; fromDate: string; toDate: string }

type Props = {
    position?: CalendarPosition
    queueCount: number
    queue: ReactNode
    timeZone: string
    items: readonly AppointmentSummary[]
    fromDate: string
    toDate: string
    canCreate: boolean
    canEdit: boolean
    api: AppointmentsApi
    onRangeChange: (position: CalendarPosition) => void
    onSelectEvent: (appointmentId: string) => void
    onSelectSlot: (date: string, startTime: string, endTime: string) => void
    onMoved: (message: string) => void
    onMoveError: (message: string) => void
}

export default function AppointmentsCalendar({
    position,
    queueCount,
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
    const locale = language === 'vi' ? viLocale : language
    const weekday = useMemo(() => new Intl.DateTimeFormat(language, { weekday: 'long', timeZone: 'UTC' }), [language])
    const foldSide = useMediaQuery('(width < 1440px)')
    const today = branchDate(timeZone)
    // A date filter changed in the list takes precedence over the previous calendar position.
    const saved = position?.fromDate === fromDate && position.toDate === toDate ? position : undefined
    const anchor = saved?.anchor ?? (today >= fromDate && today <= toDate ? today : fromDate)
    const view = saved?.view ?? (fromDate === toDate ? 'timeGridDay' : 'timeGridWeek')
    const gridRef = useRef<HTMLDivElement>(null)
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
                    extendedProps: {
                        version: item.version,
                        customer: item.customerName,
                        serviceText,
                        staffLabel,
                        label: [
                            formatLocalRange(item.localStart, item.localServiceEnd, language),
                            item.customerName,
                            staffLabel,
                            serviceText,
                            copy.statuses[item.status],
                        ]
                            .filter(Boolean)
                            .join(' · '),
                    },
                }
            }),
        [items, canEdit, copy, language]
    )

    // FullCalendar scrolls vertically inside the week grid. Keep its hours aligned when the outer grid pans.
    useEffect(() => {
        const grid = gridRef.current?.querySelector<HTMLElement>('.fc-view-harness')
        if (!grid || view !== 'timeGridWeek') return
        function syncAxis() {
            if (grid) grid.style.setProperty('--week-offset', grid.scrollLeft + 'px')
        }
        const center = () => {
            const week = grid.querySelector('.fc-timeGridWeek-view')
            if (!week) return
            const cell =
                week.querySelector<HTMLElement>(`th[data-date="${today}"]`) ??
                week.querySelector<HTMLElement>(`th[data-date="${anchor}"]`)
            if (cell) {
                const axis = week.querySelector('th.fc-timegrid-axis')?.clientWidth ?? 0
                const preceding = Math.floor((grid.clientWidth - axis) / cell.offsetWidth / 2)
                grid.scrollLeft = cell.offsetLeft - axis - preceding * cell.offsetWidth
            }
            syncAxis()
        }
        const resize = new ResizeObserver(center)
        resize.observe(grid)
        const week = grid.querySelector('.fc-timeGridWeek-view')
        if (week) resize.observe(week)
        grid.addEventListener('scroll', syncAxis)
        return () => {
            resize.disconnect()
            grid.removeEventListener('scroll', syncAxis)
        }
    }, [anchor, today, view])

    function handleDatesSet(arg: DatesSetArg) {
        const current = fromCalendarDate(arg.view.calendar.getDate())
        const start = fromCalendarDate(arg.start)
        const endInclusive = shiftIsoDate(fromCalendarDate(arg.end), -1)
        const key = `${start}|${endInclusive}`
        if (key !== lastRangeRef.current || current !== anchor || arg.view.type !== view) {
            lastRangeRef.current = key
            onRangeChange({ view: arg.view.type, anchor: current, fromDate: start, toDate: endInclusive })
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
            if (extractErrorCode(err) === 'work.conflict') onSelectEvent(eventId)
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
                    locale={locale}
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
            <div ref={gridRef} className="appointments-calendar" data-readonly={canEdit ? 'false' : 'true'}>
                <FullCalendar
                    ref={calendarRef}
                    plugins={[dayGridPlugin, timeGridPlugin, interactionPlugin]}
                    initialView={view}
                    initialDate={anchor}
                    timeZone="UTC"
                    locale={locale}
                    firstDay={1}
                    allDaySlot={false}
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
                    dayHeaderContent={({ date, view }) => {
                        if (view.type === 'dayGridMonth') return copy.shortDays[date.getUTCDay()]
                        const iso = fromCalendarDate(date)
                        return (
                            <time
                                className="appointments-calendar__date"
                                dateTime={iso}
                                aria-current={iso === today ? 'date' : undefined}
                            >
                                {weekday.format(date)}
                                <strong>{date.getUTCDate()}</strong>
                            </time>
                        )
                    }}
                    eventContent={({ event, timeText, view }) => {
                        if (view.type === 'dayGridMonth') return true
                        const { customer, staffLabel, serviceText } = event.extendedProps
                        return (
                            <div className="appointments-calendar__booking">
                                <span className="fc-event-time">{timeText}</span>
                                <strong>{customer}</strong>
                                {serviceText && <span>{serviceText}</span>}
                                <span>{staffLabel}</span>
                            </div>
                        )
                    }}
                    eventDidMount={({ el, event }) => {
                        const label = event.extendedProps.label
                        el.title = label
                        el.setAttribute('aria-label', label)
                    }}
                    headerToolbar={{
                        left: 'title',
                        center: 'prev,next today',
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
            {foldSide ? (
                <details className="appointments-planner__more">
                    <summary>
                        {copy.views.month}
                        {queue && ` · ${copy.queue.title} (${queueCount})`}
                    </summary>
                    {side}
                </details>
            ) : (
                side
            )}
        </div>
    )
}
