import { Toast } from '@/components/Toast/Toast'
import { useEffect } from 'react'
import { Button, Typography } from '@mui/material'
import { HttpStatusCode, isAxiosError } from 'axios'
import { errorMessage } from '@/locales/administration'
import { useAdminCopy } from '@/hooks/useAdminCopy'
import type { AdminProps } from '@/features/administration/types/AdminProps'

export function AdminReadFailure({
    error,
    retry,
    refresh,
    recheck,
}: Pick<AdminProps, 'refresh' | 'recheck'> & { error: unknown; retry: () => void }) {
    const { t } = useAdminCopy()
    useEffect(() => {
        if (!isAxiosError(error)) return
        if (error.response?.status === HttpStatusCode.Unauthorized) recheck()
        if (error.response?.status === HttpStatusCode.Forbidden || error.response?.status === HttpStatusCode.NotFound)
            refresh()
    }, [error, refresh, recheck])
    return (
        <Toast event={error} severity="warning" action={<Button onClick={retry}>{t('retry')}</Button>}>
            {t('readError')}
        </Toast>
    )
}

export function AdminLoading() {
    const { t } = useAdminCopy()
    return <Typography role="status">{t('loading')}</Typography>
}

export function WriteError({ code, reload, onReload }: { code?: string; reload: boolean; onReload: () => void }) {
    const { t } = useAdminCopy()
    if (!code) return null
    return (
        <Toast severity="error" action={reload ? <Button onClick={onReload}>{t('retry')}</Button> : undefined}>
            {t(errorMessage(code))}
        </Toast>
    )
}
