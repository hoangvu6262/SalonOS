import { Alert, Button, LinearProgress, Typography } from '@mui/material'
import { useLanguage } from '@/hooks/useLanguage'
import type { useScopedRead } from '@/hooks/useScopedRead'
import { appointmentMessages } from '@/locales/appointments'

type Props = {
    read: ReturnType<typeof useScopedRead<readonly unknown[]>>
    label: string
    failure: string
    empty?: string
}

export function AppointmentReadStatus({ read, label, failure, empty }: Props) {
    const { language } = useLanguage()
    if (read.state.status === 'loading') return <LinearProgress aria-label={label} />
    if (read.state.status === 'failed') {
        return (
            <Alert
                severity="warning"
                action={<Button onClick={read.retry}>{appointmentMessages[language].actions.refresh}</Button>}
            >
                {failure}
            </Alert>
        )
    }
    if (empty && !read.state.data.length) return <Typography color="text.secondary">{empty}</Typography>
    return null
}
