import EventNoteOutlined from '@mui/icons-material/EventNoteOutlined'
import CalendarViewWeekOutlined from '@mui/icons-material/CalendarViewWeekOutlined'
import { useState, useCallback } from 'react'
import { Button, Stack, Typography, Tabs, Tab } from '@mui/material'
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

type Props = AdminProps & { branch: Branch; access: Access }
export function WorkingSchedulePage(props: Props) {
    const { branch, access, organizationId: org } = props
    const { language } = useLanguage()
    const t = availabilityMessages[language]
    const manage = can(access, grants.availabilityManage)
    const [dates, setDates] = useState(false)
    const [target, setTarget] = useState<EditTarget>()
    const { control } = useForm({
        resolver: zodResolver(filters),
        defaultValues: { week: startOfWeek(branchDate(branch.timeZone)), employee: '' },
    })
    const [week, employee] = useWatch({ control, name: ['week', 'employee'] })
    const load = useCallback(
        (signal: AbortSignal) => readSchedule(org, branch.id, week, signal),
        [org, branch.id, week]
    )
    const { state, retry } = useScopedRead(JSON.stringify([org, branch.id, week]), load)
    const write = useAdminWrite(props)
    const formatter = new Intl.DateTimeFormat(language, { weekday: 'short', timeZone: 'UTC' })
    const names = weekdays.map((_, i) => formatter.format(new Date(dayAt(week, i))))
    if (state.status === 'failed') return <AdminReadFailure {...props} error={state.error} retry={retry} />
    if (state.status !== 'ready') return <AdminLoading />
    const { rows, version } = state.data
    const selected = rows.find(row => row.employeeId === employee)
    const visible = selected ? [selected] : rows
    const exceptions = visible.flatMap(row => row.exceptions.map(exception => ({ row, exception })))
    const hours = (periods: Period[]) =>
        periods.length ? periods.map(p => clock(p.start) + '–' + clock(p.end)).join(' · ') : t.off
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
            <div className="admin-form__fields">
                <Controller
                    control={control}
                    name="week"
                    render={({ field }) => (
                        <DateField
                            label={t.week}
                            value={field.value}
                            onChange={next => {
                                if (next) field.onChange(startOfWeek(next))
                            }}
                        />
                    )}
                />
                <Controller
                    control={control}
                    name="employee"
                    render={({ field }) => (
                        <SelectField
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
            <WriteError code={write.error} reload={!!write.reloadRequired} onReload={reload} />
            {!visible.length ? (
                <Typography>{t.empty}</Typography>
            ) : !dates ? (
                <AdminTable
                    label={t.weekly}
                    rows={visible}
                    rowKey={r => r.employeeId}
                    columns={[
                        { key: 'employee', label: t.person, render: r => <strong>{r.name}</strong> },
                        ...weekdays.map((day, i) => ({
                            key: String(day),
                            label: names[i],
                            render: (row: (typeof rows)[number]) => {
                                const periods = row.week.find(w => w.weekday === day)?.periods ?? []
                                const value = periods.length ? hours(periods) : t.noPeriods
                                const exception = row.exceptions.find(x => x.day === dayAt(week, i))
                                const summary = (
                                    <span className={exception ? 'schedule-cell is-overridden' : 'schedule-cell'}>
                                        {periods.length ? (
                                            periods.map(p => (
                                                <span key={p.start} className="schedule-cell__period">
                                                    {clock(p.start)}–{clock(p.end)}
                                                </span>
                                            ))
                                        ) : (
                                            <span className="schedule-cell__off">{value}</span>
                                        )}
                                        {exception && (
                                            <span className="schedule-cell__exception">{hours(exception.periods)}</span>
                                        )}
                                    </span>
                                )
                                return manage ? (
                                    <Button
                                        size="small"
                                        className="schedule-cell__button"
                                        aria-label={[
                                            row.name,
                                            names[i],
                                            value,
                                            exception && exception.day + ' ' + hours(exception.periods),
                                        ]
                                            .filter(Boolean)
                                            .join(' ')}
                                        onClick={() => setTarget({ row, weekday: day })}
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
            ) : !exceptions.length ? (
                <Typography>{t.noDates}</Typography>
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
            {manage && target && (
                <ScheduleEditor
                    {...props}
                    target={target}
                    rows={rows}
                    version={version}
                    week={week}
                    names={names}
                    branchId={branch.id}
                    close={() => setTarget(undefined)}
                    reload={reload}
                />
            )}
        </Stack>
    )
}
