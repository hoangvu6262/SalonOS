import { useCallback, useState } from 'react'
import { Button, Chip, Stack, Typography } from '@mui/material'
import AddRounded from '@mui/icons-material/AddRounded'
import BlockRounded from '@mui/icons-material/BlockRounded'
import EditOutlined from '@mui/icons-material/EditOutlined'
import type { AdminProps } from '@/features/administration/types/AdminProps'
import { useScopedRead } from '@/hooks/useScopedRead'
import { AdminLoading, AdminReadFailure, WriteError } from '@/features/administration/components/AdminState/AdminState'
import { catalog, disableRole, roles, type Role } from '@/api/administration'
import { ConfirmationDialog } from '@/features/administration/components/ConfirmationDialog/ConfirmationDialog'
import { AdminTable } from '@/features/administration/components/AdminTable/AdminTable'
import { RowAction } from '@/features/administration/components/RowAction/RowAction'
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
            <header className="admin-heading app-shell__page-heading">
                <div>
                    <Typography className="app-shell__title" component="h1">
                        {t('roles')}
                    </Typography>
                    <Typography variant="body2" color="text.secondary">
                        {t('roleIntro').replace('{organization}', organizationName)}
                    </Typography>
                </div>
                <Button
                    variant="contained"
                    disableElevation
                    startIcon={<AddRounded />}
                    onClick={() => setEditing('new')}
                >
                    {t('createRole')}
                </Button>
            </header>
            {editing && (editing === 'new' || role) && (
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
            {!!items.length && (
                <AdminTable
                    label={t('roles')}
                    rows={items}
                    rowKey={item => item.id}
                    columns={[
                        { key: 'role', label: t('roleLabel'), render: item => item.name },
                        {
                            key: 'status',
                            label: t('status'),
                            render: item => (
                                <Chip
                                    size="small"
                                    color={item.isActive ? 'success' : 'default'}
                                    variant="outlined"
                                    label={t(item.isActive ? 'active' : 'disabled')}
                                />
                            ),
                        },
                        {
                            key: 'actions',
                            label: t('rowActions'),
                            actions: true,
                            render: item => (
                                <div className="admin-row-actions">
                                    {canEdit(item) && (
                                        <RowAction label={t('editRole')} onClick={() => setEditing(item.id)}>
                                            <EditOutlined fontSize="small" />
                                        </RowAction>
                                    )}
                                    {item.isActive && (
                                        <RowAction
                                            label={t('disableRole')}
                                            destructive
                                            disabled={reloading || write.pending || !!write.reloadRequired}
                                            onClick={() => setDisabling(item)}
                                        >
                                            <BlockRounded fontSize="small" />
                                        </RowAction>
                                    )}
                                </div>
                            ),
                        },
                    ]}
                />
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
