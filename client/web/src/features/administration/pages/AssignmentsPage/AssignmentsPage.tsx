import { useCallback, useState } from 'react'
import { Button, Stack, Typography } from '@mui/material'
import AddRounded from '@mui/icons-material/AddRounded'
import PersonRemoveOutlined from '@mui/icons-material/PersonRemoveOutlined'
import { useScopedRead } from '@/hooks/useScopedRead'
import type { AdminProps } from '@/features/administration/types/AdminProps'
import { AdminLoading, AdminReadFailure, WriteError } from '@/features/administration/components/AdminState/AdminState'
import { AdminTable } from '@/features/administration/components/AdminTable/AdminTable'
import { RowAction } from '@/features/administration/components/RowAction/RowAction'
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
            <header className="admin-heading app-shell__page-heading">
                <div>
                    <Typography className="app-shell__title" component="h1">
                        {t('assignments')}
                    </Typography>
                    <Typography variant="body2" color="text.secondary">
                        {t('assignmentIntro').replace('{organization}', organizationName)}
                    </Typography>
                </div>
                <Button
                    variant="contained"
                    disableElevation
                    startIcon={<AddRounded />}
                    onClick={() => setEditing(true)}
                >
                    {t('assignRole')}
                </Button>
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
            {!!assignments.length && (
                <AdminTable
                    label={t('assignments')}
                    rows={assignments}
                    rowKey={item => item.id}
                    columns={[
                        { key: 'member', label: t('member'), render: item => describe(item)[0] },
                        { key: 'scope', label: t('scope'), render: item => describe(item)[1] },
                        { key: 'role', label: t('roleLabel'), render: item => describe(item)[2] },
                        {
                            key: 'actions',
                            label: t('rowActions'),
                            actions: true,
                            render: item => (
                                <RowAction
                                    label={t('removeRole')}
                                    destructive
                                    disabled={reloading || write.pending || !!write.reloadRequired}
                                    onClick={() => setRemoving(item)}
                                >
                                    <PersonRemoveOutlined fontSize="small" />
                                </RowAction>
                            ),
                        },
                    ]}
                />
            )}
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
