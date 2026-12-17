import { useCallback, useState } from 'react'
import { FormControlLabel, Paper, Stack, Switch, Typography } from '@mui/material'
import { useScopedRead } from '../../hooks/useScopedRead'
import type { AdminProps } from '../access/accessApi'
import { labels } from '../access/labels'
import { AdminLoading, AdminReadFailure, WriteError } from './AdminState'
import { features, setFeature, type Feature } from './api'
import { ConfirmationDialog } from './ConfirmationDialog'
import { useAdminCopy } from './messages'
import { useAdminWrite } from './useAdminWrite'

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
  const change = (item: Feature, enabled: boolean) => write.run(() => setFeature(organizationId, item, enabled),
    () => { setDisabling(undefined); retry() }, () => setDisabling(undefined))
  return <Stack spacing={2}>
    <Typography variant="h4" component="h1">{t('features')}</Typography>
    <Typography color="text.secondary">{organizationName} · {t('organization')}</Typography>
    <WriteError code={write.error} reload={!!write.reloadRequired} onReload={() => { retry(); write.reset() }} />
    {state.data.map(item => <Paper key={item.code} variant="outlined" sx={{ p: 2 }}>
      {item.isToggleable ? <FormControlLabel label={name(item)}
        control={<Switch checked={item.isEnabled} disabled={reloading || write.pending || !!write.reloadRequired}
          onChange={() => item.isEnabled ? setDisabling(item) : void change(item, true)} />} /> :
        <Typography>{name(item)} · <span>{t('alwaysOn')}</span></Typography>}
    </Paper>)}
    <ConfirmationDialog open={!!disabling} title={t('disableFeature')} confirmLabel={t('disable')}
      description={disabling ? organizationName + ' · ' + t('organization') + ' · ' + name(disabling) : ''}
      pending={write.pending} onCancel={() => setDisabling(undefined)}
      onConfirm={() => disabling ? void change(disabling, false) : undefined} />
  </Stack>
}
