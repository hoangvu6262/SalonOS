import { useState } from 'react'
import { Button, Paper, Typography } from '@mui/material'
import ContentCopyRounded from '@mui/icons-material/ContentCopyRounded'
import { Toast } from '@/components/Toast/Toast'
import { useEmployeeCopy } from '@/hooks/useEmployeeCopy'

export function InvitationToken({ token }: { token: string }) {
    const { t } = useEmployeeCopy()
    const [result, setResult] = useState<'copied' | 'copyFailed'>()
    async function copy() {
        setResult(undefined)
        try {
            await navigator.clipboard.writeText(token)
            setResult('copied')
        } catch {
            setResult('copyFailed')
        }
    }

    return (
        <>
            <Typography color="text.secondary">{t('invitationHelp')}</Typography>
            <Paper variant="outlined" className="employee-invitation-token">
                {token}
            </Paper>
            <Button startIcon={<ContentCopyRounded />} onClick={copy}>
                {t('copy')}
            </Button>
            {result && <Toast severity={result === 'copied' ? 'success' : 'error'}>{t(result)}</Toast>}
        </>
    )
}
