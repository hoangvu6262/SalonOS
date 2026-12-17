import { useCallback, useState } from 'react'
import { Button, Stack, Typography } from '@mui/material'
import type { AdminProps } from '../access/accessApi'
import { useScopedRead } from '../../hooks/useScopedRead'
import { AdminLoading, AdminReadFailure, WriteError } from './AdminState'
import { catalog, disableRole, roles, type Role } from './api'
import { ConfirmationDialog } from './ConfirmationDialog'
import { RoleEditor } from './RoleEditor'
import { useAdminCopy } from './messages'
import { useAdminWrite } from './useAdminWrite'
import './Administration.scss'

export function RolesPage(props: AdminProps) {
  const { organizationId, organizationName, organizationAccess } = props
  const { t } = useAdminCopy()
  const load = useCallback((signal: AbortSignal) =>
    Promise.all([roles(organizationId, signal), catalog(organizationId, signal)]), [organizationId])
  const { state, retry, reloading } = useScopedRead(organizationId, load)
  const [editing, setEditing] = useState<string>()
  const [disabling, setDisabling] = useState<Role>()
  const write = useAdminWrite(props)
  if (state.status === 'failed') return <AdminReadFailure {...props} error={state.error} retry={retry} />
  if (state.status === 'loading') return <AdminLoading />
  const [items, permissions] = state.data
  const role = items.find(item => item.id === editing)
  const canEdit = (item: Role) => item.isActive && item.permissions.every(code => organizationAccess.permissions.includes(code))
  return <Stack spacing={2}>
    <Typography variant="h4" component="h1">{t('roles')}</Typography>
    <Typography color="text.secondary">{organizationName}</Typography>
    {editing ? <RoleEditor reloading={reloading} key={editing} {...props} role={role} permissions={permissions}
      onClose={() => setEditing(undefined)} reload={retry} /> :
      <Button variant="contained" sx={{ alignSelf: 'start' }} onClick={() => setEditing('new')}>{t('createRole')}</Button>}
    <WriteError code={write.error} reload={!!write.reloadRequired} onReload={() => { retry(); write.reset() }} />
    {!items.length && <Typography>{t('noRoles')}</Typography>}
    <ul className="admin-records">{items.map(item => <li key={item.id}>
      <Stack direction="row" gap={1} flexWrap="wrap" alignItems="center">
        <Typography fontWeight="medium">{item.name}</Typography>
        <Typography color="text.secondary">{t(item.isActive ? 'active' : 'disabled')}</Typography>
        {canEdit(item) && <Button onClick={() => setEditing(item.id)}>{t('editRole')}</Button>}
        {item.isActive && <Button color="error" disabled={reloading || write.pending || !!write.reloadRequired}
          onClick={() => setDisabling(item)}>{t('disableRole')}</Button>}
      </Stack>
    </li>)}</ul>
    <ConfirmationDialog open={!!disabling} title={t('disableRole')}
      description={disabling ? organizationName + ' · ' + disabling.name : ''} pending={write.pending}
      onCancel={() => setDisabling(undefined)}
      onConfirm={() => {
        if (!disabling) return
        void write.run(() => disableRole(organizationId, disabling), () => {
          setDisabling(undefined)
          if (editing === disabling.id) setEditing(undefined)
          retry()
        }, () => setDisabling(undefined))
      }} />
  </Stack>
}
