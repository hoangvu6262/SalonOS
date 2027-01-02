import { Alert, Button, Divider, LinearProgress, Stack, Typography } from '@mui/material'
import { useState } from 'react'
import type { AppointmentView, AppointmentsApi, WorkRevision } from '@/api/appointments'
import { useLanguage } from '@/hooks/useLanguage'
import { useAppointmentWork } from '@/hooks/useAppointmentWork'
import { formatBranchInstant } from '@/utils/branchDate'
import { workMessages } from '@/locales/completedWork'

export function WorkSummary({ row, appointment }: { row: WorkRevision; appointment: AppointmentView }) {
    const { language } = useLanguage()
    const copy = workMessages[language]
    const stamp = (instant: string) => formatBranchInstant(instant, appointment.branchTimeZone, language)
    const { source, currency } = row
    return (
        <Stack spacing={1} sx={{ overflowWrap: 'anywhere' }}>
            <Typography variant="subtitle2">
                {copy.version} {row.revision} · {stamp(row.submittedAt)}
            </Typography>
            <Typography variant="body2">
                {copy.actor} · {row.actorMemberId}
            </Typography>
            <Typography variant="body2">
                {copy.employee} ·{' '}
                {row.employeeId === appointment.employeeId ? appointment.employeeName : row.employeeId}
            </Typography>
            <Typography variant="body2">
                {stamp(row.startAt)} – {stamp(row.serviceEndAt)}
            </Typography>
            <Divider />
            <Typography variant="subtitle2">{copy.fees}</Typography>
            <Typography variant="body2">
                {source.name} · {source.fixedFee} {source.currency} + {source.percentage}%
            </Typography>
            {row.payments.map((line, index) => (
                <Typography key={index}>
                    {line.methodName} · {line.amount} {currency} ({line.methodPercentage}%)
                </Typography>
            ))}
            <Typography>
                {copy.paid} · {row.paid} {currency}
            </Typography>
            <Typography>
                {copy.points} · {row.points} · {copy.discount} · {row.discount} {currency}
            </Typography>
            <Typography variant="subtitle1">
                {copy.gross} · {row.sampleGross} {currency}
            </Typography>
            {row.notes && <Typography sx={{ whiteSpace: 'pre-wrap' }}>{row.notes}</Typography>}
        </Stack>
    )
}

export function WorkHistory({ api, appointment }: { api: AppointmentsApi; appointment: AppointmentView }) {
    const { language } = useLanguage()
    const copy = workMessages[language]
    const [open, setOpen] = useState(false)
    const read = useAppointmentWork(api, appointment, open, true)
    return (
        <Stack spacing={2}>
            <Button aria-expanded={open} onClick={() => setOpen(!open)}>
                {copy.history}
            </Button>
            {open &&
                (read.state.status === 'loading' ? (
                    <LinearProgress />
                ) : read.state.status === 'failed' ? (
                    <Alert severity="error" action={<Button onClick={read.retry}>{copy.retry}</Button>}>
                        {copy.unavailable}
                    </Alert>
                ) : (
                    read.state.data.revisions.slice(1).map(row => (
                        <Stack key={row.revision} spacing={1}>
                            <Divider>{copy.previous}</Divider>
                            <WorkSummary row={row} appointment={appointment} />
                        </Stack>
                    ))
                ))}
        </Stack>
    )
}
