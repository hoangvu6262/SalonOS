import { useCallback, useState } from 'react'
import { Button, IconButton, Menu, MenuItem, Stack, Typography } from '@mui/material'
import AddRounded from '@mui/icons-material/AddRounded'
import MoreHorizRounded from '@mui/icons-material/MoreHorizRounded'
import { useScopedRead } from '@/hooks/useScopedRead'
import type { AdminProps } from '@/features/administration/types/AdminProps'
import { AdminLoading, AdminReadFailure, WriteError } from '@/features/administration/components/AdminState/AdminState'
import { assignmentData, removeAssignment, type Assignment } from '@/api/administration'
import { AssignmentEditor } from '@/features/administration/components/AssignmentEditor/AssignmentEditor'
import { ConfirmationDialog } from '@/features/administration/components/ConfirmationDialog/ConfirmationDialog'
import { useAdminCopy } from '@/hooks/useAdminCopy'
import { useAdminWrite } from '@/hooks/useAdminWrite'
import '@/assets/scss/Administration.scss'

export function AssignmentsPage(props: AdminProps) {
    const { organizationId, organizationName } = props
    const { t } = useAdminCopy()
    const load = useCallback((signal: AbortSignal) => assignmentData(organizationId, signal), [organizationId])
    const { state, retry, reloading } = useScopedRead(organizationId, load)
    const [editing, setEditing] = useState(false)
    const [removing, setRemoving] = useState<Assignment>()
    const [rowMenu, setRowMenu] = useState<{ anchor: HTMLElement; item: Assignment }>()
    const write = useAdminWrite(props)
    if (state.status === 'failed') return <AdminReadFailure {...props} error={state.error} retry={retry} />
    if (state.status === 'loading') return <AdminLoading />
    const [roles, targets, assignments] = state.data
    function describe(item: Assignment) {
        const target = targets.find(candidate => candidate.memberId === item.memberId)
        return [
            target?.email ?? t('unavailableMember'),
            item.branchId
                ? (target?.branches.find(branch => branch.id === item.branchId)?.name ?? t('branch'))
                : t('organization'),
            roles.find(role => role.id === item.roleId)?.name ?? t('unsupported'),
        ]
    }
    return (
        <Stack spacing={2}>
            <header className="admin-heading">
                <div>
                    <Typography className="app-shell__title" component="h1">
                        {t(editing ? 'assignRole' : 'assignments')}
                    </Typography>
                    <Typography variant="body2" color="text.secondary">
                        {editing ? organizationName : t('assignmentIntro').replace('{organization}', organizationName)}
                    </Typography>
                </div>
                {!editing && (
                    <Button
                        variant="contained"
                        disableElevation
                        startIcon={<AddRounded />}
                        onClick={() => setEditing(true)}
                    >
                        {t('assignRole')}
                    </Button>
                )}
            </header>
            {editing && (
                <AssignmentEditor
                    reloading={reloading}
                    {...props}
                    roles={roles}
                    targets={targets}
                    assignments={assignments}
                    onClose={() => setEditing(false)}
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
            {!assignments.length && <Typography>{t('noAssignments')}</Typography>}
            {!editing && !!assignments.length && (
                <div className="admin-sheet admin-sheet--table" role="table" aria-label={t('assignments')}>
                    <div className="admin-assignment admin-assignment--header" role="row">
                        <span role="columnheader">{t('member')}</span>
                        <span role="columnheader">{t('scope')}</span>
                        <span role="columnheader">{t('roleLabel')}</span>
                        <span role="columnheader" aria-label={t('rowActions')} />
                    </div>
                    {assignments.map(item => {
                        const [member, scope, role] = describe(item)
                        return (
                            <div className="admin-assignment" role="row" key={item.id}>
                                <div role="cell" className="admin-assignment__member">
                                    {member}
                                </div>
                                <div role="cell">
                                    <span className="admin-assignment__label">{t('scope')}</span>
                                    {scope}
                                </div>
                                <div role="cell">
                                    <span className="admin-assignment__label">{t('roleLabel')}</span>
                                    {role}
                                </div>
                                <div role="cell" className="admin-assignment__more">
                                    <IconButton
                                        size="small"
                                        aria-label={t('rowActions') + ' · ' + member}
                                        aria-haspopup="menu"
                                        disabled={reloading || write.pending || !!write.reloadRequired}
                                        onClick={event => setRowMenu({ anchor: event.currentTarget, item })}
                                    >
                                        <MoreHorizRounded />
                                    </IconButton>
                                </div>
                            </div>
                        )
                    })}
                </div>
            )}
            <Menu anchorEl={rowMenu?.anchor} open={!!rowMenu} onClose={() => setRowMenu(undefined)}>
                <MenuItem
                    onClick={() => {
                        setRemoving(rowMenu?.item)
                        setRowMenu(undefined)
                    }}
                >
                    {t('removeRole')}
                </MenuItem>
            </Menu>
            <ConfirmationDialog
                open={!!removing}
                title={t('removeRole')}
                pending={write.pending}
                description={removing ? [organizationName, ...describe(removing)].join(' · ') : ''}
                onCancel={() => setRemoving(undefined)}
                onConfirm={() => {
                    if (removing)
                        void write.run(
                            () => removeAssignment(organizationId, removing),
                            () => {
                                setRemoving(undefined)
                                retry()
                            },
                            () => setRemoving(undefined)
                        )
                }}
            />
        </Stack>
    )
}
