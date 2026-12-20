import { useId, useLayoutEffect, type ReactNode } from 'react'
import { Alert, IconButton, Snackbar, Typography, type AlertColor } from '@mui/material'
import CloseRounded from '@mui/icons-material/CloseRounded'
import { useLanguage } from '@/hooks/useLanguage'
import { useToast } from '@/hooks/useToast'
import { toastMessages } from '@/locales/toast'
import './Toast.scss'

const durationMs = { success: 3500, info: 5000, warning: 7000, error: 8000 }

type Props = { severity: AlertColor; children: ReactNode; action?: ReactNode; keepMessage?: boolean; event?: unknown }

export function Toast({ severity, children, action, keepMessage, event }: Props) {
    const id = useId()
    const { language } = useLanguage()
    const { active, show, dismiss } = useToast()
    // Keep the toast inside its owning dialog for focus trapping and screen readers.
    useLayoutEffect(() => {
        show(id)
        return () => dismiss(id)
    }, [id, show, dismiss, event])

    // An unavailable save must always have a way to retry, even after dismissal.
    if (active !== id) return keepMessage ? <Typography>{children}</Typography> : (action ?? null)
    const close = () => dismiss(id)
    return (
        <Snackbar
            open
            className="salon-toast"
            anchorOrigin={{ vertical: 'bottom', horizontal: 'right' }}
            autoHideDuration={action ? null : durationMs[severity]}
            onClose={(_, reason) => {
                if (reason !== 'clickaway') close()
            }}
        >
            <Alert
                severity={severity}
                role={severity === 'error' || severity === 'warning' ? 'alert' : 'status'}
                variant="standard"
                elevation={4}
                action={
                    <>
                        {action}
                        <IconButton
                            aria-label={toastMessages[language].dismiss}
                            color="inherit"
                            size="small"
                            onClick={close}
                        >
                            <CloseRounded fontSize="small" />
                        </IconButton>
                    </>
                }
            >
                {children}
            </Alert>
        </Snackbar>
    )
}
