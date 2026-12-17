import { useCallback, useState } from 'react'
import { Button, Chip, Stack, Typography } from '@mui/material'
import AddRounded from '@mui/icons-material/AddRounded'
import type { AdminProps } from '@/features/administration/types/AdminProps'
import { useScopedRead } from '@/hooks/useScopedRead'
import { AdminLoading, AdminReadFailure, WriteError } from '@/features/administration/components/AdminState/AdminState'
import { catalog, disableRole, roles, type Role } from '@/api/administration'
import { ConfirmationDialog } from '@/features/administration/components/ConfirmationDialog/ConfirmationDialog'
import { RoleEditor } from '@/features/administration/components/RoleEditor/RoleEditor'
import { useAdminCopy } from '@/hooks/useAdminCopy'
import { useAdminWrite } from '@/hooks/useAdminWrite'
import '@/assets/scss/Administration.scss'

export function RolesPage(props: AdminProps) {
    const { organizationId, organizationName, organizationAccess } = props
    const { t } = useAdminCopy()
    const load = useCallback(
        (signal: AbortSignal) => Promise.all([roles(organizationId, signal), catalog(organizationId, signal)]),
        [organizationId]
    )
    const { state, retry, reloading } = useScopedRead(organizationId, load)
    const [editing, setEditing] = useState<string>()
    const [disabling, setDisabling] = useState<Role>()
    const write = useAdminWrite(props)
    if (state.status === 'failed') return <AdminReadFailure {...props} error={state.error} retry={retry} />
    if (state.status === 'loading') return <AdminLoading />
    const [items, permissions] = state.data
    const role = items.find(item => item.id === editing)
    const canEdit = (item: Role) =>
        item.isActive && item.permissions.every(code => organizationAccess.permissions.includes(code))
    return (
        <Stack spacing={2}>
            <header className="admin-heading">
                <div>
                    <Typography className="app-shell__title" component="h1">
                        {t(editing ? (role ? 'editRoleTitle' : 'createRole') : 'roles')}
                    </Typography>
                    <Typography variant="body2" color="text.secondary">
                        {editing ? organizationName : t('roleIntro').replace('{organization}', organizationName)}
                    </Typography>
                </div>
                {!editing && (
                    <Button
                        variant="contained"
                        disableElevation
                        startIcon={<AddRounded />}
                        onClick={() => setEditing('new')}
                    >
                        {t('createRole')}
                    </Button>
                )}
            </header>
            {editing && (
                <RoleEditor
                    reloading={reloading}
                    key={editing}
                    {...props}
                    role={role}
                    permissions={permissions}
                    onClose={() => setEditing(undefined)}
                    reload={retry}
                />
            )}
            <WriteError
                code={write.error}
                reload={!!write.reloadRequired}
                onReload={() => {
                    retry()
                    write.reset()
                }}
            />
            {!items.length && <Typography>{t('noRoles')}</Typography>}
            {!editing && !!items.length && (
                <ul className="admin-sheet admin-sheet--table admin-records">
                    {items.map(item => (
                        <li key={item.id}>
                            <Stack direction="row" gap={1} flexWrap="wrap" alignItems="center">
                                <Typography fontWeight="medium">{item.name}</Typography>
                                <Chip size="small" label={t(item.isActive ? 'active' : 'disabled')} />
                                {canEdit(item) && <Button onClick={() => setEditing(item.id)}>{t('editRole')}</Button>}
                                {item.isActive && (
                                    <Button
                                        color="error"
                                        disabled={reloading || write.pending || !!write.reloadRequired}
                                        onClick={() => setDisabling(item)}
                                    >
                                        {t('disableRole')}
                                    </Button>
                                )}
                            </Stack>
                        </li>
                    ))}
                </ul>
            )}
            <ConfirmationDialog
                open={!!disabling}
                title={t('disableRole')}
                description={disabling ? organizationName + ' · ' + disabling.name : ''}
                pending={write.pending}
                onCancel={() => setDisabling(undefined)}
                onConfirm={() => {
                    if (!disabling) return
                    void write.run(
                        () => disableRole(organizationId, disabling),
                        () => {
                            setDisabling(undefined)
                            if (editing === disabling.id) setEditing(undefined)
                            retry()
                        },
                        () => setDisabling(undefined)
                    )
                }}
            />
        </Stack>
    )
}
