import { useCallback, useState } from 'react'
import { Button, Stack, Typography } from '@mui/material'
import { useScopedRead } from '../../hooks/useScopedRead'
import type { AdminProps } from '../access/accessApi'
import { AdminLoading, AdminReadFailure, WriteError } from './AdminState'
import { assignmentData, removeAssignment, type Assignment } from './api'
import { AssignmentEditor } from './AssignmentEditor'
import { ConfirmationDialog } from './ConfirmationDialog'
import { useAdminCopy } from './messages'
import { useAdminWrite } from './useAdminWrite'
import './Administration.scss'

export function AssignmentsPage(props: AdminProps) {
  const { organizationId, organizationName } = props
  const { t } = useAdminCopy()
  const load = useCallback((signal: AbortSignal) => assignmentData(organizationId, signal), [organizationId])
  const { state, retry, reloading } = useScopedRead(organizationId, load)
  const [editing, setEditing] = useState(false)
  const [removing, setRemoving] = useState<Assignment>()
  const write = useAdminWrite(props)
  if (state.status === 'failed') return <AdminReadFailure {...props} error={state.error} retry={retry} />
  if (state.status === 'loading') return <AdminLoading />
  const [roles, targets, assignments] = state.data
  function describe(item: Assignment) {
    const target = targets.find(candidate => candidate.memberId === item.memberId)
    return [target?.email ?? t('unavailableMember'),
      item.branchId ? target?.branches.find(branch => branch.id === item.branchId)?.name ?? t('branch') : t('organization'),
      roles.find(role => role.id === item.roleId)?.name ?? t('unsupported')]
  }
  return <Stack spacing={2}>
    <Typography variant="h4" component="h1">{t('assignments')}</Typography>
    <Typography color="text.secondary">{organizationName}</Typography>
    {editing ? <AssignmentEditor reloading={reloading} {...props} roles={roles} targets={targets} assignments={assignments}
      onClose={() => setEditing(false)} reload={retry} /> :
      <Button variant="contained" sx={{ alignSelf: 'start' }} onClick={() => setEditing(true)}>{t('assignRole')}</Button>}
    <WriteError code={write.error} reload={!!write.reloadRequired} onReload={() => { retry(); write.reset() }} />
    {!assignments.length && <Typography>{t('noAssignments')}</Typography>}
    <ul className="admin-records">{assignments.map(item => <li className="admin-assignment" key={item.id}>
      {describe(item).map((piece, index) => <Typography key={index}>{piece}</Typography>)}
      <Button color="error" disabled={reloading || write.pending || !!write.reloadRequired}
        onClick={() => setRemoving(item)}>{t('removeRole')}</Button>
    </li>)}</ul>
    <ConfirmationDialog open={!!removing} title={t('removeRole')} pending={write.pending}
      description={removing ? [organizationName, ...describe(removing)].join(' · ') : ''}
      onCancel={() => setRemoving(undefined)} onConfirm={() => {
        if (removing) void write.run(() => removeAssignment(organizationId, removing),
          () => { setRemoving(undefined); retry() }, () => setRemoving(undefined))
      }} />
  </Stack>
}
