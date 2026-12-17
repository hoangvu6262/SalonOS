import { useId } from 'react'
import { Alert, Button, FormControl, FormHelperText, FormLabel, NativeSelect, Stack } from '@mui/material'
import { Controller, useForm, useWatch, type Control } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import type { AdminProps } from '../access/accessApi'
import { assign, type Assignment, type Role, type Target } from './api'
import { WriteError } from './AdminState'
import { useAdminWrite } from './useAdminWrite'
import { useAdminCopy } from './messages'

const scopes = { organization: 'organization', branch: 'branch' } as const
type Input = { memberId: string, scope: string, branchId: string, roleId: string }

function Select({ control, name, label, entries, onChange }: {
  control: Control<Input>, name: keyof Input, label: string,
  entries: { id: string, name: string }[], onChange?: (value: string) => void
}) {
  const id = useId()
  const { t } = useAdminCopy()
  return <Controller control={control} name={name} render={({ field, fieldState }) =>
    <FormControl error={fieldState.invalid}>
      <FormLabel htmlFor={id}>{label}</FormLabel>
      <NativeSelect value={field.value} inputRef={field.ref} inputProps={{ id,
        'aria-describedby': fieldState.invalid ? id + '-error' : undefined }}
        onBlur={field.onBlur} onChange={event => {
          if (onChange) onChange(event.target.value)
          else field.onChange(event)
        }}>
        <option value="">{t('choose')}</option>
        {entries.map(entry => <option key={entry.id} value={entry.id}>{entry.name}</option>)}
      </NativeSelect>
      {fieldState.invalid && <FormHelperText id={id + '-error'}>{t('invalidSelection')}</FormHelperText>}
    </FormControl>} />
}

export function AssignmentEditor({ roles, targets, assignments, onClose, reload, reloading, ...props }: AdminProps & {
  roles: Role[], targets: Target[], assignments: Assignment[], onClose: () => void, reload: () => void, reloading: boolean
}) {
  const { t } = useAdminCopy()
  const eligible = roles.filter(role => role.isActive &&
    role.permissions.every(code => props.organizationAccess.permissions.includes(code)))
  const schema = z.object({
    memberId: z.string().refine(id => targets.some(t => t.memberId === id)),
    scope: z.string().refine(scope => scope === scopes.organization || scope === scopes.branch),
    branchId: z.string(),
    roleId: z.string().refine(id => eligible.some(role => role.id === id)),
  }).refine(value => value.scope === scopes.organization ||
    targets.find(target => target.memberId === value.memberId)?.branches.some(branch => branch.id === value.branchId),
  { path: ['branchId'] })
  const empty = { memberId: '', branchId: '', roleId: '', scope: '' }
  const form = useForm<Input>({ resolver: zodResolver(schema), defaultValues: empty })
  const [memberId, scope, workingBranchId, roleId] = useWatch({
    control: form.control, name: ['memberId', 'scope', 'branchId', 'roleId'],
  })
  const branchId = scope === scopes.organization ? null : workingBranchId
  const member = targets.find(item => item.memberId === memberId)
  const current = assignments.find(item => item.memberId === memberId && item.branchId === branchId)
  const newRole = eligible.find(item => item.id === roleId)
  const previous = roles.find(item => item.id === current?.roleId)
  const scopeLabel = scope === scopes.organization ? t('organization') :
    member?.branches.find(branch => branch.id === branchId)?.name
  const write = useAdminWrite(props)
  const submit = form.handleSubmit(values => {
    if (reloading || write.reloadRequired) return
    const targetBranch = values.scope === scopes.organization ? null : values.branchId
    const existing = assignments.find(item => item.memberId === values.memberId && item.branchId === targetBranch)
    return write.run(() => assign(props.organizationId, values.memberId, targetBranch, values.roleId, existing),
      () => { onClose(); reload() })
  })
  return <Stack component="form" onSubmit={submit} spacing={2} noValidate>
    <Select name="memberId" control={form.control} label={t('member')}
      entries={targets.map(target => ({ id: target.memberId, name: target.email }))}
      onChange={id => form.reset({ ...empty, memberId: id })} />
    <Select name="scope" control={form.control} label={t('scope')}
      entries={[{ id: scopes.organization, name: t('organization') },
        ...(member?.branches.length ? [{ id: scopes.branch, name: t('branch') }] : [])]} />
    {scope === scopes.branch && <Select name="branchId" control={form.control}
      label={t('memberBranch')} entries={member?.branches ?? []} />}
    <Select name="roleId" control={form.control} label={t('newRole')} entries={eligible} />
    {member && scopeLabel && newRole && <Alert severity="info">
      {member.email} · {scopeLabel} · {previous ? previous.name + ' → ' : ''}{newRole.name}
    </Alert>}
    <WriteError code={write.error} reload={!!write.reloadRequired}
      onReload={() => { reload(); write.reset() }} />
    <Stack direction="row" gap={1}>
      <Button type="submit" variant="contained" disabled={reloading || write.pending || !!write.reloadRequired}>
        {t(current ? 'replaceRole' : 'save')}
      </Button>
      <Button type="button" onClick={onClose}>{t('cancel')}</Button>
    </Stack>
  </Stack>
}
