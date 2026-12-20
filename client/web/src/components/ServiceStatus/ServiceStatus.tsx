import { Toast } from '@/components/Toast/Toast'
import { Button, Stack, Typography } from '@mui/material'
import { useEffect, useState } from 'react'
import { checkReadiness } from '@/api/health'
import { serviceStates } from '@/constants/system'
import { startup } from '@/locales/status'
import { useLanguage } from '@/hooks/useLanguage'

type ServiceState = (typeof serviceStates)[keyof typeof serviceStates]
const initialRequest = 0
const nextRequest = 1

export function ServiceStatus() {
    const startupMessages = startup[useLanguage().language]
    const [state, setState] = useState<ServiceState>(serviceStates.pending)
    const [request, setRequest] = useState(initialRequest)

    useEffect(() => {
        const controller = new AbortController()
        void checkReadiness(controller.signal).then(
            () => {
                if (!controller.signal.aborted) setState(serviceStates.ready)
            },
            () => {
                if (!controller.signal.aborted) setState(serviceStates.unavailable)
            }
        )
        return () => controller.abort()
    }, [request])

    const retry = () => {
        setState(serviceStates.pending)
        setRequest(value => value + nextRequest)
    }

    return (
        <Stack spacing={2}>
            {state === serviceStates.pending || request === initialRequest ? (
                <Typography role="status">{startupMessages[state]}</Typography>
            ) : (
                <Toast keepMessage key={request} severity={state === serviceStates.ready ? 'success' : 'warning'}>
                    {startupMessages[state]}
                </Toast>
            )}
            <Button variant="outlined" onClick={retry} disabled={state === serviceStates.pending}>
                {startupMessages.retry}
            </Button>
        </Stack>
    )
}
