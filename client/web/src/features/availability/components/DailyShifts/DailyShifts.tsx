import { useCallback } from 'react'
import ArrowForwardRounded from '@mui/icons-material/ArrowForwardRounded'
import ScheduleRounded from '@mui/icons-material/ScheduleRounded'
import { Avatar, Button, Typography } from '@mui/material'
import { readSchedule } from '@/api/availability'
import { clock, startOfWeek } from '@/features/availability/schemas/schedule'
import { useScopedRead } from '@/hooks/useScopedRead'
import { useLanguage } from '@/hooks/useLanguage'
import { workspaceMessages } from '@/locales/workspace'
import { availabilityMessages } from '@/locales/availability'
import { routes } from '@/routes/workspace'

type Props = { organizationId: string; branchId: string; today: string; refreshToken: unknown }
export function DailyShifts({ organizationId, branchId, today, refreshToken }: Props) {
    const { language } = useLanguage()
    const copy = workspaceMessages[language]
    const week = startOfWeek(today)
    const load = useCallback(
        (signal: AbortSignal) => readSchedule(organizationId, branchId, week, signal),
        [organizationId, branchId, week]
    )
    const { state, retry } = useScopedRead(JSON.stringify([organizationId, branchId, week]), load, refreshToken)
    const weekday = new Date(today).getUTCDay()
    const shifts =
        state.status === 'ready'
            ? state.data.rows.flatMap(row => {
                  const exception = row.exceptions.find(entry => entry.day === today)
                  const periods = exception
                      ? exception.dayOff
                          ? []
                          : exception.periods
                      : row.week.find(day => day.weekday === weekday)?.periods
                  return periods?.length ? [{ id: row.employeeId, name: row.name, periods }] : []
              })
            : []
    return (
        <section className="daily-shifts">
            <header>
                <h2>{copy.shifts}</h2>
                {state.status === 'ready' && <strong>{shifts.length}</strong>}
            </header>
            {state.status === 'loading' ? (
                <Typography role="status">{copy.loading}</Typography>
            ) : state.status === 'failed' ? (
                <p role="alert">
                    {copy.error} <Button onClick={retry}>{copy.retry}</Button>
                </p>
            ) : shifts.length === 0 ? (
                <div className="overview-empty" role="status">
                    <ScheduleRounded />
                    {availabilityMessages[language].noPeriods}
                </div>
            ) : (
                <ul>
                    {shifts.map(row => (
                        <li key={row.id}>
                            <Avatar aria-hidden="true">
                                {row.name
                                    .trim()
                                    .split(/\s+/)
                                    .slice(-2)
                                    .map(word => word.charAt(0))
                                    .join('')
                                    .toLocaleUpperCase(language)}
                            </Avatar>
                            <div>
                                <strong>{row.name}</strong>
                                <span>
                                    {row.periods
                                        .map(period => clock(period.start) + '–' + clock(period.end))
                                        .join(', ')}
                                </span>
                            </div>
                        </li>
                    ))}
                </ul>
            )}
            <Button className="overview-link" endIcon={<ArrowForwardRounded />} href={routes.schedule}>
                {copy.openSchedule}
            </Button>
        </section>
    )
}
