import { useId } from 'react'
import { Button, Checkbox, FormControlLabel, Stack, Typography } from '@mui/material'
import { InputField } from '@/components/InputField/InputField'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { z } from 'zod'
import { LanguageSwitch } from '@/components/LanguageSwitch/LanguageSwitch'
import { Modal } from '@/components/Modal/Modal'
import type { AdminProps } from '@/features/administration/types/AdminProps'
import { labels } from '@/locales/access'
import { byFeature } from '@/features/access/utils/capabilities'
import { saveRole, type Permission, type Role, type RoleInput } from '@/api/administration'
import { useAdminWrite } from '@/hooks/useAdminWrite'
import { WriteError } from '@/features/administration/components/AdminState/AdminState'
import { useAdminCopy } from '@/hooks/useAdminCopy'

export function RoleEditor({
    role,
    permissions,
    onClose,
    reload,
    reloading,
    ...props
}: AdminProps & {
    role?: Role
    permissions: Permission[]
    onClose: () => void
    reload: () => void
    reloading: boolean
}) {
    const { language, t } = useAdminCopy()
    const allowed = new Set(
        permissions.map(p => p.code).filter(code => props.organizationAccess.permissions.includes(code))
    )
    const schema = z.object({
        name: z.string().trim().min(1),
        permissions: z.array(z.string().refine(code => allowed.has(code))),
    })
    const form = useForm<RoleInput>({
        resolver: zodResolver(schema),
        defaultValues: { name: role?.name ?? '', permissions: role?.permissions ?? [] },
    })
    const checked = useWatch({ control: form.control, name: 'permissions' })
    const { ref, ...name } = form.register('name')
    const write = useAdminWrite(props)
    const formId = useId()
    const readOnly = !!role && (!role.isActive || role.permissions.some(code => !allowed.has(code)))
    const duplicate = write.error === 'roles.duplicate_name'
    const submit = form.handleSubmit(input => {
        if (readOnly || reloading || write.reloadRequired) return
        return write.run(
            () => saveRole(props.organizationId, input, role),
            () => {
                onClose()
                reload()
            }
        )
    })
    return (
        <Modal
            open
            title={t(role ? 'editRoleTitle' : 'createRole')}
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
                        disabled={readOnly || reloading || write.pending || !!write.reloadRequired}
                    >
                        {t('save')}
                    </Button>
                </>
            }
        >
            <Stack id={formId} component="form" onSubmit={submit} spacing={2} noValidate>
                <InputField
                    {...name}
                    inputRef={ref}
                    label={t('roleName')}
                    error={!!form.formState.errors.name || duplicate}
                    helperText={duplicate ? t('duplicateName') : form.formState.errors.name && t('requiredName')}
                />
                {Object.entries(byFeature(permissions, p => p.featureCode)).map(([key, group]) => (
                    <fieldset className="admin-permissions" key={key}>
                        <legend>{labels[key]?.[language] ?? t('unsupported')}</legend>
                        {group.map(p => (
                            <FormControlLabel
                                key={p.code}
                                label={labels[p.code]?.[language] ?? t('unsupported')}
                                control={
                                    <Checkbox
                                        size="small"
                                        checked={checked.includes(p.code)}
                                        disabled={readOnly || !allowed.has(p.code)}
                                        onChange={(_, enabled) =>
                                            form.setValue(
                                                'permissions',
                                                enabled
                                                    ? [...checked, p.code]
                                                    : checked.filter(code => code !== p.code),
                                                { shouldDirty: true, shouldValidate: true }
                                            )
                                        }
                                    />
                                }
                            />
                        ))}
                    </fieldset>
                ))}
                <WriteError
                    code={duplicate ? undefined : write.error}
                    reload={!!write.reloadRequired}
                    onReload={() => {
                        reload()
                        write.reset()
                    }}
                />
                {role && (
                    <Typography variant="body2" color="text.secondary">
                        {t('changeRoleHelp')}
                    </Typography>
                )}
            </Stack>
        </Modal>
    )
}
