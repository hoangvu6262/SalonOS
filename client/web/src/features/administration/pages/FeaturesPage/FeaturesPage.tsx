import { useCallback, useState } from 'react'
import { Paper, Stack, Switch, Typography } from '@mui/material'
import { useScopedRead } from '@/hooks/useScopedRead'
import type { AdminProps } from '@/features/administration/types/AdminProps'
import { labels } from '@/locales/access'
import { AdminLoading, AdminReadFailure, WriteError } from '@/features/administration/components/AdminState/AdminState'
import { features, setFeature, type Feature } from '@/api/administration'
import { ConfirmationDialog } from '@/features/administration/components/ConfirmationDialog/ConfirmationDialog'
import { useAdminCopy } from '@/hooks/useAdminCopy'
import { useAdminWrite } from '@/hooks/useAdminWrite'
import '@/assets/scss/Administration.scss'

export function FeaturesPage(props: AdminProps) {
    const { organizationId, organizationName } = props
    const { language, t } = useAdminCopy()
    const load = useCallback((signal: AbortSignal) => features(organizationId, signal), [organizationId])
    const { state, retry, reloading } = useScopedRead(organizationId, load)
    const [disabling, setDisabling] = useState<Feature>()
    const write = useAdminWrite(props)
    if (state.status === 'failed') return <AdminReadFailure {...props} error={state.error} retry={retry} />
    if (state.status === 'loading') return <AdminLoading />
    const name = (item: Feature) => labels[item.code]?.[language] ?? t('unsupported')
    const change = (item: Feature, enabled: boolean) =>
        write.run(
            () => setFeature(organizationId, item, enabled),
            () => {
                setDisabling(undefined)
                retry()
            },
            () => setDisabling(undefined)
        )
    return (
        <Stack spacing={2}>
            <header className="admin-heading">
                <div>
                    <Typography className="app-shell__title" component="h1">
                        {t('features')}
                    </Typography>
                    <Typography variant="body2" color="text.secondary">
                        {t('featureIntro').replace('{organization}', organizationName)}
                    </Typography>
                </div>
            </header>
            <WriteError
                code={write.error}
                reload={!!write.reloadRequired}
                onReload={() => {
                    retry()
                    write.reset()
                }}
            />
            <Paper variant="outlined" className="admin-sheet">
                {state.data.map(item => (
                    <div className="admin-feature" key={item.code}>
                        <Typography component="span" fontWeight={600}>
                            {name(item)}
                        </Typography>
                        <div className="admin-feature__state">
                            <Typography variant="body2" color="text.secondary">
                                {t(item.isToggleable ? (item.isEnabled ? 'enabled' : 'off') : 'alwaysOn')}
                            </Typography>
                            {item.isToggleable && (
                                <Switch
                                    size="small"
                                    checked={item.isEnabled}
                                    slotProps={{ input: { 'aria-label': name(item) } }}
                                    disabled={reloading || write.pending || !!write.reloadRequired}
                                    onChange={() => (item.isEnabled ? setDisabling(item) : void change(item, true))}
                                />
                            )}
                        </div>
                    </div>
                ))}
            </Paper>
            <ConfirmationDialog
                open={!!disabling}
                title={t('disableFeature')}
                confirmLabel={t('disable')}
                description={disabling ? organizationName + ' · ' + t('organization') + ' · ' + name(disabling) : ''}
                pending={write.pending}
                onCancel={() => setDisabling(undefined)}
                onConfirm={() => (disabling ? void change(disabling, false) : undefined)}
            />
        </Stack>
    )
}
