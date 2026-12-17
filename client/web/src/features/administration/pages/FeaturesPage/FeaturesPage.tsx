import { useCallback, useState } from 'react'
import { Chip, Stack, Switch, Tooltip, Typography } from '@mui/material'
import LockOutlined from '@mui/icons-material/LockOutlined'
import { AdminTable } from '@/features/administration/components/AdminTable/AdminTable'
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
            <header className="admin-heading app-shell__page-heading">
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
            <AdminTable
                label={t('features')}
                rows={state.data}
                rowKey={item => item.code}
                columns={[
                    { key: 'feature', label: t('features'), render: name },
                    {
                        key: 'status',
                        label: t('status'),
                        render: item => (
                            <Chip
                                size="small"
                                variant="outlined"
                                color={item.isEnabled ? 'success' : 'default'}
                                label={t(item.isToggleable ? (item.isEnabled ? 'enabled' : 'off') : 'alwaysOn')}
                            />
                        ),
                    },
                    {
                        key: 'actions',
                        label: t('rowActions'),
                        actions: true,
                        render: item =>
                            item.isToggleable ? (
                                <Switch
                                    size="small"
                                    checked={item.isEnabled}
                                    slotProps={{ input: { 'aria-label': name(item) } }}
                                    disabled={reloading || write.pending || !!write.reloadRequired}
                                    onChange={() => (item.isEnabled ? setDisabling(item) : void change(item, true))}
                                />
                            ) : (
                                <Tooltip title={t('alwaysOn')}>
                                    <LockOutlined color="disabled" fontSize="small" aria-hidden="true" />
                                </Tooltip>
                            ),
                    },
                ]}
            />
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
