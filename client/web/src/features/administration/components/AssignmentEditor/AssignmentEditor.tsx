import { useId } from 'react'
import { Button, Stack, Typography } from '@mui/material'
import { SelectField, type SelectOption } from '@/components/SelectField/SelectField'
import { Controller, useForm, useWatch, type Control } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { LanguageSwitch } from '@/components/LanguageSwitch/LanguageSwitch'
import { Modal } from '@/components/Modal/Modal'
import type { AdminProps } from '@/features/administration/types/AdminProps'
import { assign, type Assignment, type Role, type Target } from '@/api/administration'
import { WriteError } from '@/features/administration/components/AdminState/AdminState'
import { useAdminWrite } from '@/hooks/useAdminWrite'
import { useAdminCopy } from '@/hooks/useAdminCopy'

const scopes = { organization: 'organization', branch: 'branch' } as const
type Input = { memberId: string; scope: string; branchId: string; roleId: string }

function AssignmentSelect({
    control,
    name,
    label,
    entries,
    onChange,
}: {
    control: Control<Input>
    name: keyof Input
    label: string
    entries: SelectOption[]
    onChange?: (value: string) => void
}) {
    const { t } = useAdminCopy()
    return (
        <Controller
            control={control}
            name={name}
            render={({ field, fieldState }) => (
                <SelectField
                    label={label}
                    options={entries}
                    placeholder={t('choose')}
                    name={field.name}
                    value={field.value}
                    inputRef={field.ref}
                    onBlur={field.onBlur}
                    onChange={onChange ?? field.onChange}
                    error={fieldState.invalid}
                    helperText={fieldState.invalid ? t('invalidSelection') : undefined}
                />
            )}
        />
    )
}

export function AssignmentEditor({
    roles,
    targets,
    assignments,
    onClose,
    reload,
    reloading,
    ...props
}: AdminProps & {
    roles: Role[]
    targets: Target[]
    assignments: Assignment[]
    onClose: () => void
    reload: () => void
    reloading: boolean
}) {
    const { t } = useAdminCopy()
    const eligible = roles.filter(
        role => role.isActive && role.permissions.every(code => props.organizationAccess.permissions.includes(code))
    )
    const schema = z
        .object({
            memberId: z.string().refine(id => targets.some(t => t.memberId === id)),
            scope: z.string().refine(scope => scope === scopes.organization || scope === scopes.branch),
            branchId: z.string(),
            roleId: z.string().refine(id => eligible.some(role => role.id === id)),
        })
        .refine(
            value =>
                value.scope === scopes.organization ||
                targets
                    .find(target => target.memberId === value.memberId)
                    ?.branches.some(branch => branch.id === value.branchId),
            { path: ['branchId'] }
        )
    const empty = { memberId: '', branchId: '', roleId: '', scope: '' }
    const form = useForm<Input>({ resolver: zodResolver(schema), defaultValues: empty })
    const [memberId, scope, workingBranchId, roleId] = useWatch({
        control: form.control,
        name: ['memberId', 'scope', 'branchId', 'roleId'],
    })
    const branchId = scope === scopes.organization ? null : workingBranchId
    const member = targets.find(item => item.memberId === memberId)
    const current = assignments.find(item => item.memberId === memberId && item.branchId === branchId)
    const newRole = eligible.find(item => item.id === roleId)
    const previous = roles.find(item => item.id === current?.roleId)
    const scopeLabel =
        scope === scopes.organization
            ? t('organization')
            : member?.branches.find(branch => branch.id === branchId)?.name
    const write = useAdminWrite(props)
    const formId = useId()
    const submit = form.handleSubmit(values => {
        if (reloading || write.reloadRequired) return
        const targetBranch = values.scope === scopes.organization ? null : values.branchId
        const existing = assignments.find(item => item.memberId === values.memberId && item.branchId === targetBranch)
        return write.run(
            () => assign(props.organizationId, values.memberId, targetBranch, values.roleId, existing),
            () => {
                onClose()
                reload()
            }
        )
    })
    return (
        <Modal
            open
            title={t('assignRole')}
            closeLabel={t('close')}
            onClose={onClose}
            busy={write.pending}
            size="wide"
            headerActions={<LanguageSwitch />}
            actions={
                <>
                    <Button type="button" onClick={onClose} disabled={write.pending}>
                        {t('cancel')}
                    </Button>
                    <Button
                        type="submit"
                        form={formId}
                        variant="contained"
                        disableElevation
                        disabled={reloading || write.pending || !!write.reloadRequired}
                    >
                        {t(current ? 'replaceRole' : 'save')}
                    </Button>
                </>
            }
        >
            <Stack id={formId} component="form" onSubmit={submit} spacing={2} noValidate>
                <AssignmentSelect
                    name="memberId"
                    control={form.control}
                    label={t('member')}
                    entries={targets.map(target => ({ id: target.memberId, name: target.email }))}
                    onChange={id => form.reset({ ...empty, memberId: id })}
                />
                <div className="admin-form__fields">
                    <AssignmentSelect
                        name="scope"
                        control={form.control}
                        label={t('scope')}
                        entries={[
                            { id: scopes.organization, name: t('organization') },
                            ...(member?.branches.length ? [{ id: scopes.branch, name: t('branch') }] : []),
                        ]}
                    />
                    {scope === scopes.branch && (
                        <AssignmentSelect
                            name="branchId"
                            control={form.control}
                            label={t('memberBranch')}
                            entries={member?.branches ?? []}
                        />
                    )}
                </div>
                <AssignmentSelect name="roleId" control={form.control} label={t('newRole')} entries={eligible} />
                {member && scopeLabel && newRole && (
                    <Typography color="text.secondary" variant="body2">
                        {member.email} · {scopeLabel} · {previous ? previous.name + ' → ' : ''}
                        {newRole.name}
                    </Typography>
                )}
                <WriteError
                    code={write.error}
                    reload={!!write.reloadRequired}
                    onReload={() => {
                        reload()
                        write.reset()
                    }}
                />
            </Stack>
        </Modal>
    )
}
