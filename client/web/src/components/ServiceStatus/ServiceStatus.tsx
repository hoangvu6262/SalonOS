import { Alert, Button, Stack } from '@mui/material'
import { useEffect, useState } from 'react'
import { checkReadiness } from '../../api/health'
import { serviceStates, startupMessages } from '../../constants/system'

type ServiceState = (typeof serviceStates)[keyof typeof serviceStates]
const initialRequest = 0
const nextRequest = 1

export function ServiceStatus() {
  const [state, setState] = useState<ServiceState>(serviceStates.pending)
  const [request, setRequest] = useState(initialRequest)

  useEffect(() => {
    const controller = new AbortController()
    void checkReadiness(controller.signal).then(
      () => { if (!controller.signal.aborted) setState(serviceStates.ready) },
      () => { if (!controller.signal.aborted) setState(serviceStates.unavailable) },
    )
    return () => controller.abort()
  }, [request])

  const retry = () => {
    setState(serviceStates.pending)
    setRequest((value) => value + nextRequest)
  }

  return (
    <Stack spacing={2} aria-live="polite">
      <Alert severity={state === serviceStates.ready ? 'success' : state === serviceStates.unavailable ? 'warning' : 'info'}>
        {startupMessages[state]}
      </Alert>
      <Button variant="outlined" onClick={retry} disabled={state === serviceStates.pending}>
        {startupMessages.retry}
      </Button>
    </Stack>
  )
}
