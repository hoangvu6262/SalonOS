import ChevronLeftRounded from '@mui/icons-material/ChevronLeftRounded'
import ChevronRightRounded from '@mui/icons-material/ChevronRightRounded'
import PeopleOutlineRounded from '@mui/icons-material/PeopleOutlineRounded'
import AddRounded from '@mui/icons-material/AddRounded'
import EventNoteOutlined from '@mui/icons-material/EventNoteOutlined'
import CalendarViewWeekOutlined from '@mui/icons-material/CalendarViewWeekOutlined'
import { useState, useCallback } from 'react'
import {
    Button,
    Checkbox,
    FormControlLabel,
    IconButton,
    Stack,
    Typography,
    Tabs,
    Tab,
    useMediaQuery,
} from '@mui/material'
import { Controller, useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { readSchedule, saveSchedule, type Period } from '@/api/availability'
import type { Access, Branch } from '@/api/access'
import { AdminTable } from '@/components/AdminTable/AdminTable'
import { DateField } from '@/components/DateField/DateField'
import { SelectField } from '@/components/SelectField/SelectField'
import { can, grants } from '@/features/access/utils/capabilities'
import { AdminLoading, AdminReadFailure, WriteError } from '@/features/administration/components/AdminState/AdminState'
import type { AdminProps } from '@/features/administration/types/AdminProps'
import { ScheduleEditor, type EditTarget } from '@/features/availability/components/ScheduleEditor/ScheduleEditor'
import { filters, startOfWeek, dayAt, clock, weekdays } from '@/features/availability/schemas/schedule'
import { useAdminWrite } from '@/hooks/useAdminWrite'
import { useLanguage } from '@/hooks/useLanguage'
import { useScopedRead } from '@/hooks/useScopedRead'
import { availabilityMessages } from '@/locales/availability'
import { labels } from '@/locales/access'
import { branchDate } from '@/utils/branchDate'
import '@/assets/scss/Administration.scss'
import '@/assets/scss/WorkingSchedule.scss'

function periodLabel(period: Period) {
    return clock(period.start) + '–' + clock(period.end)
}

function renderPeriod(period: Period) {
    return <span key={period.start}>{periodLabel(period)}</span>
}

type Props = AdminProps & { branch: Branch; access: Access }
export function WorkingSchedulePage(props: Props) {
    const { branch, access, organizationId: org } = props
    const { language } = useLanguage()
    const t = availabilityMessages[language]
    const manage = can(access, grants.availabilityManage)
    const [dates, setDates] = useState(false)
    const [target, setTarget] = useState<EditTarget>()
    const compact = useMediaQuery(theme => theme.breakpoints.down('sm'))
    const today = branchDate(branch.timeZone)
    const currentWeek = startOfWeek(today)
    const { control, setValue } = useForm({
        resolver: zodResolver(filters),
        defaultValues: { week: currentWeek, employee: '', scheduledOnly: false },
    })
    const [week, employee, scheduledOnly] = useWatch({ control, name: ['week', 'employee', 'scheduledOnly'] })
    const load = useCallback(
        (signal: AbortSignal) => readSchedule(org, branch.id, week, signal),
        [org, branch.id, week]
    )
    const { state, retry } = useScopedRead(JSON.stringify([org, branch.id, week]), load)
    const write = useAdminWrite(props)
    const formatter = new Intl.DateTimeFormat(language, { weekday: 'short', timeZone: 'UTC' })
    const days = weekdays.map((weekday, i) => {
        const date = dayAt(week, i)
        return { weekday, date, name: formatter.format(new Date(date)) }
    })
    const range = new Intl.DateTimeFormat(language, {
        ...(compact ? { dateStyle: 'short' } : { day: 'numeric', month: 'short', year: 'numeric' }),
        timeZone: 'UTC',
    }).formatRange(new Date(week), new Date(days[days.length - 1].date))
    const { rows, version } = state.status === 'ready' ? state.data : { rows: [], version: 0 }
    const selected = rows.find(row => row.employeeId === employee)
    const visible = selected ? [selected] : rows
    const schedule = visible.map(row => ({
        row,
        shifts: days.map(({ weekday, date }) => {
            const periods = row.week.find(w => w.weekday === weekday)?.periods ?? []
            const exception = row.exceptions.find(x => x.day === date)
            return { periods, exception }
        }),
    }))
    const filtered = scheduledOnly
        ? schedule.filter(({ shifts }) =>
              shifts.some(({ periods, exception }) =>
                  exception ? !exception.dayOff && exception.periods.length > 0 : periods.length > 0
              )
          )
        : schedule
    const exceptions = visible.flatMap(row => row.exceptions.map(exception => ({ row, exception })))
    const hours = (periods: Period[]) => (periods.length ? periods.map(periodLabel).join(' · ') : t.off)
    function reload() {
        setTarget(undefined)
        write.reset()
        retry()
    }
    return (
        <Stack spacing={2}>
            <header className="admin-heading app-shell__page-heading">
                <div>
                    <Typography className="app-shell__title" component="h1">
                        {labels.availability[language]}
                    </Typography>
                    <Typography color="text.secondary" variant="body2">
                        {branch.name} · {branch.timeZone}
                    </Typography>
                </div>
                {dates && manage && visible.length > 0 && (
                    <Button variant="contained" onClick={() => setTarget({ row: visible[0] })}>
                        {t.newDate}
                    </Button>
                )}
            </header>
            <Tabs
                aria-label={labels.availability[language]}
                value={dates ? 'dates' : 'weekly'}
                onChange={(_, v) => setDates(v === 'dates')}
            >
                <Tab value="weekly" icon={<CalendarViewWeekOutlined />} label={t.weekly} />
                <Tab value="dates" icon={<EventNoteOutlined />} label={t.exceptions} />
            </Tabs>
            <Stack className={dates ? 'schedule-panel' : 'schedule-panel schedule-panel--week'}>
                <div className="schedule-toolbar">
                    <Controller
                        control={control}
                        name="week"
                        render={({ field }) => (
                            <div className="schedule-toolbar__week">
                                <Button
                                    variant="outlined"
                                    disabled={week === currentWeek}
                                    onClick={() => field.onChange(currentWeek)}
                                >
                                    {t.current}
                                </Button>
                                <IconButton
                                    aria-label={t.previous}
                                    onClick={() => field.onChange(dayAt(week, -weekdays.length))}
                                >
                                    <ChevronLeftRounded />
                                </IconButton>
                                <IconButton
                                    aria-label={t.next}
                                    onClick={() => field.onChange(dayAt(week, weekdays.length))}
                                >
                                    <ChevronRightRounded />
                                </IconButton>
                                <DateField
                                    label={t.week}
                                    buttonLabel={range}
                                    value={week}
                                    onChange={date => field.onChange(startOfWeek(date))}
                                />
                            </div>
                        )}
                    />
                    <div className="schedule-toolbar__filters">
                        {!dates && (
                            <Controller
                                control={control}
                                name="scheduledOnly"
                                render={({ field }) => (
                                    <FormControlLabel
                                        label={t.scheduledOnly}
                                        control={
                                            <Checkbox
                                                size="small"
                                                checked={field.value}
                                                onChange={(_, checked) => field.onChange(checked)}
                                            />
                                        }
                                    />
                                )}
                            />
                        )}
                        <div className="schedule-toolbar__employee">
                            <PeopleOutlineRounded fontSize="small" />
                            <Controller
                                control={control}
                                name="employee"
                                render={({ field }) => (
                                    <SelectField
                                        compact
                                        label={t.person}
                                        value={selected?.employeeId ?? ''}
                                        allowEmpty
                                        placeholder={t.all}
                                        onChange={field.onChange}
                                        options={rows.map(r => ({ id: r.employeeId, name: r.name }))}
                                    />
                                )}
                            />
                        </div>
                    </div>
                </div>
                <WriteError code={write.error} reload={!!write.reloadRequired} onReload={reload} />
                {state.status === 'failed' ? (
                    <AdminReadFailure {...props} error={state.error} retry={retry} />
                ) : state.status !== 'ready' ? (
                    <AdminLoading />
                ) : !visible.length || (dates ? !exceptions.length : !filtered.length) ? (
                    <div className="schedule-panel__empty" role="status">
                        <EventNoteOutlined />
                        <Typography variant="body2">
                            {!visible.length ? t.empty : dates ? t.noDates : t.noShifts}
                        </Typography>
                        {visible.length > 0 && (!dates || selected) && (
                            <Button
                                onClick={() => {
                                    setValue('employee', '')
                                    setValue('scheduledOnly', false)
                                }}
                            >
                                {t.clear}
                            </Button>
                        )}
                    </div>
                ) : !dates ? (
                    <AdminTable
                        label={t.weekly}
                        scrollOnMobile
                        rows={filtered}
                        rowKey={({ row }) => row.employeeId}
                        columns={[
                            {
                                key: 'employee',
                                label: (
                                    <>
                                        {t.person} <span className="schedule-count">({filtered.length})</span>
                                    </>
                                ),
                                render: ({ row }) => row.name,
                            },
                            ...days.map(({ weekday, date, name }, i) => ({
                                key: date,
                                label: (
                                    <time
                                        className="schedule-day"
                                        dateTime={date}
                                        aria-current={date === today ? 'date' : undefined}
                                    >
                                        {name} <strong>{Number(date.slice(-2))}</strong>
                                    </time>
                                ),
                                render: ({ row, shifts }: (typeof schedule)[number]) => {
                                    const { periods, exception } = shifts[i]
                                    const summary = (
                                        <span className={exception ? 'schedule-cell is-overridden' : 'schedule-cell'}>
                                            {periods.length ? (
                                                periods.map(renderPeriod)
                                            ) : (
                                                <span className="schedule-cell__off" title={t.noPeriods}>
                                                    <span aria-hidden="true">—</span>
                                                    {manage && <AddRounded fontSize="small" />}
                                                    <span className="schedule-cell__description">{t.noPeriods}</span>
                                                </span>
                                            )}
                                            {exception && (
                                                <span className="schedule-cell__exception">
                                                    {exception.dayOff ? t.off : exception.periods.map(renderPeriod)}
                                                </span>
                                            )}
                                        </span>
                                    )
                                    return manage ? (
                                        <Button
                                            size="small"
                                            className="schedule-cell__button"
                                            aria-label={[
                                                row.name,
                                                name,
                                                date,
                                                periods.length ? hours(periods) : t.noPeriods,
                                                exception && t.exceptions + ' ' + hours(exception.periods),
                                            ]
                                                .filter(Boolean)
                                                .join(' ')}
                                            onClick={() => setTarget({ row, weekday })}
                                        >
                                            {summary}
                                        </Button>
                                    ) : (
                                        summary
                                    )
                                },
                            })),
                        ]}
                    />
                ) : (
                    <AdminTable
                        label={t.exceptions}
                        rows={exceptions}
                        rowKey={r => r.row.employeeId + r.exception.day}
                        columns={[
                            { key: 'employee', label: t.person, render: r => <strong>{r.row.name}</strong> },
                            { key: 'date', label: t.date, render: r => r.exception.day },
                            { key: 'hours', label: t.hours, render: r => hours(r.exception.periods) },
                            ...(manage
                                ? [
                                      {
                                          key: 'actions',
                                          label: t.actions,
                                          actions: true,
                                          render: (r: (typeof exceptions)[number]) => (
                                              <>
                                                  <Button onClick={() => setTarget(r)}>{t.edit}</Button>
                                                  <Button
                                                      disabled={write.pending || write.reloadRequired}
                                                      onClick={() =>
                                                          void write.run(
                                                              () =>
                                                                  saveSchedule(org, branch.id, r.row.employeeId, {
                                                                      expectedVersion: version,
                                                                      week: [],
                                                                      exception: {
                                                                          ...r.exception,
                                                                          dayOff: false,
                                                                          remove: true,
                                                                          periods: [],
                                                                      },
                                                                  }),
                                                              reload
                                                          )
                                                      }
                                                  >
                                                      {t.restore}
                                                  </Button>
                                              </>
                                          ),
                                      },
                                  ]
                                : []),
                        ]}
                    />
                )}
            </Stack>
            {manage && target && state.status === 'ready' && (
                <ScheduleEditor
                    {...props}
                    target={target}
                    rows={rows}
                    version={version}
                    week={week}
                    names={days.map(day => day.name)}
                    branchId={branch.id}
                    close={() => setTarget(undefined)}
                    reload={reload}
                />
            )}
        </Stack>
    )
}
