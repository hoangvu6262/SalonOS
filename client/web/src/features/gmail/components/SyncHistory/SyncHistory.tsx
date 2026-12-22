import { useCallback } from 'react'
import { Button, Typography, Stack, Paper } from '@mui/material'
import { Modal } from '@/components/Modal/Modal'
import { readRuns, type Inbox } from '@/api/gmail'
import { useScopedRead } from '@/hooks/useScopedRead'
import { useLanguage } from '@/hooks/useLanguage'
import { gmailMessages } from '@/locales/gmail'
import { AdminLoading, AdminReadFailure } from '@/features/administration/components/AdminState/AdminState'
import type { AdminProps } from '@/features/administration/types/AdminProps'
export function SyncHistory({
    row,
    close,
    revision,
    ...props
}: AdminProps & { row: Inbox; close: () => void; revision: number }) {
    const { language } = useLanguage()
    const t = gmailMessages[language]
    const load = useCallback(
        (signal: AbortSignal) => readRuns(props.organizationId, row, signal),
        [row, props.organizationId]
    )
    const { state, retry } = useScopedRead(row.id, load, undefined, revision)
    return (
        <Modal
            open
            size="wide"
            title={t.history}
            closeLabel={t.close}
            onClose={close}
            actions={
                <>
                    <Button onClick={retry}>{t.retry}</Button>
                    <Button onClick={close}>{t.close}</Button>
                </>
            }
        >
            <Stack spacing={2}>
                <Typography>{row.email}</Typography>
                {state.status === 'failed' ? (
                    <AdminReadFailure {...props} error={state.error} retry={retry} />
                ) : state.status === 'loading' ? (
                    <AdminLoading />
                ) : !state.data.length ? (
                    <Typography>{t.noRuns}</Typography>
                ) : (
                    state.data.map(run => (
                        <Paper key={run.id} variant="outlined" className="directory-empty">
                            <Typography fontWeight={600}>
                                {run.manual ? t.manual : t.automatic} · {t[run.status]}
                            </Typography>
                            <Typography variant="body2">
                                {new Date(run.queuedAt).toLocaleString(language)}
                                {run.finishedAt && ' – ' + new Date(run.finishedAt).toLocaleString(language)}
                            </Typography>
                            <Typography variant="body2">
                                {(['scanned', 'parsed', 'ignored', 'review', 'failed'] as const)
                                    .map(k => t[k] + ' ' + run[k])
                                    .join(' · ')}
                            </Typography>
                            {run.failure && (
                                <Typography color="error">
                                    {run.failure === 'revoked' ? t.ReconnectRequired : t.temporary}
                                </Typography>
                            )}
                        </Paper>
                    ))
                )}
            </Stack>
        </Modal>
    )
}
