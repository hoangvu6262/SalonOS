import type { z } from 'zod'
import { useState, useCallback, useReducer } from 'react'
import { useGmailAction } from '@/hooks/useGmailAction'
import { Button, Chip, Menu, MenuItem, Stack, Typography, Paper } from '@mui/material'
import MoreVert from '@mui/icons-material/MoreVert'
import AddRounded from '@mui/icons-material/AddRounded'
import { useForm, Controller, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { type Inbox, type Action, authorize, readInboxes, changeInbox, statuses } from '@/api/gmail'
import type { Branch } from '@/api/access'
import { AdminTable } from '@/components/AdminTable/AdminTable'
import { InputField } from '@/components/InputField/InputField'
import IconButton from '@mui/material/IconButton'
import { SelectField } from '@/components/SelectField/SelectField'
import { Toast } from '@/components/Toast/Toast'
import { can, grants } from '@/features/access/utils/capabilities'
import type { AdminProps } from '@/features/administration/types/AdminProps'
import { AdminLoading, AdminReadFailure } from '@/features/administration/components/AdminState/AdminState'
import { ConfirmationDialog } from '@/features/administration/components/ConfirmationDialog/ConfirmationDialog'
import { ConnectDialog } from '@/features/gmail/components/ConnectDialog/ConnectDialog'
import { SyncHistory } from '@/features/gmail/components/SyncHistory/SyncHistory'
import { filters } from '@/features/gmail/schemas/connection'
import { gmailMessages } from '@/locales/gmail'
import { useLanguage } from '@/hooks/useLanguage'
import { useScopedRead } from '@/hooks/useScopedRead'
import { useNotificationRefresh } from '@/hooks/useNotificationRefresh'
import '@/assets/scss/Directory.scss'
import '@/assets/scss/Administration.scss'

type Props = AdminProps & { branches: Branch[]; branchId: string | null }
export function GmailPage({ branches, branchId, ...props }: Props) {
    const { language } = useLanguage()
    const t = gmailMessages[language]
    const org = props.organizationId
    const shared = can(props.organizationAccess, grants.gmail)
    const scope = shared ? null : branchId
    const load = useCallback((signal: AbortSignal) => readInboxes(org, scope, signal), [org, scope])
    const [revision, refresh] = useReducer((value: number) => value + 1, 0)
    const { state, retry } = useScopedRead(JSON.stringify([org, scope]), load, undefined, revision)
    useNotificationRefresh(refresh, org, scope)
    const [adding, setAdding] = useState(false)
    const [history, setHistory] = useState<Inbox>()
    const [disconnect, setDisconnect] = useState<Inbox>()
    const [menu, setMenu] = useState<{ row: Inbox; anchor: HTMLElement }>()
    const { busy, notice, setNotice, run } = useGmailAction(retry, org, branchId)
    const { control, register } = useForm<z.infer<typeof filters>>({
        resolver: zodResolver(filters),
        defaultValues: { search: '', branch: '', status: '' },
    })
    const { ref, ...search } = register('search')
    const [term, branch, status] = useWatch({ control, name: ['search', 'branch', 'status'] })
    const rows =
        state.status === 'ready'
            ? state.data.filter(
                  r =>
                      r.email.toLowerCase().includes(term.trim().toLowerCase()) &&
                      (!status || status === r.status) &&
                      (!branch || branch === (r.branchId ?? 'shared'))
              )
            : []
    function act(action: Action | 'history') {
        if (!menu) return
        const row = menu.row
        setMenu(undefined)
        if (action === 'history') setHistory(row)
        else if (action === 'disconnect') setDisconnect(row)
        else void run(signal => changeInbox(org, row, action, signal), action)
    }
    const problem =
        notice === 'error' || notice === 'configuration' || notice === 'failedConsent' || notice === 'revocation'
    const selected = menu?.row
    const actions: (Action | 'history')[] = ['history', 'reconnect']
    if (selected?.status === 'Active') actions.unshift('sync', 'disable')
    if (selected?.status === 'Disabled') actions.unshift('enable')
    if (selected?.status !== 'Disconnected') actions.push('disconnect')
    return (
        <Stack spacing={2}>
            <header className="admin-heading app-shell__page-heading">
                <div>
                    <Typography className="app-shell__title" component="h1">
                        {t.title}
                    </Typography>
                    <Typography variant="body2" color="text.secondary">
                        {t.summary}
                    </Typography>
                </div>
                <Button
                    variant="contained"
                    disabled={busy}
                    startIcon={<AddRounded />}
                    onClick={() => {
                        setNotice(undefined)
                        setAdding(true)
                    }}
                >
                    {t.connect}
                </Button>
            </header>
            <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}>
                <InputField {...search} inputRef={ref} label={t.search} type="search" />
                <Controller
                    control={control}
                    name="status"
                    render={({ field }) => (
                        <SelectField
                            label={t.status}
                            value={field.value}
                            inputRef={field.ref}
                            onChange={field.onChange}
                            placeholder={t.all}
                            allowEmpty
                            options={statuses.map(id => ({ id, name: t[id] }))}
                        />
                    )}
                />
                {shared && (
                    <Controller
                        control={control}
                        name="branch"
                        render={({ field }) => (
                            <SelectField
                                label={t.branch}
                                value={field.value}
                                inputRef={field.ref}
                                onChange={field.onChange}
                                placeholder={t.all}
                                allowEmpty
                                options={[{ id: 'shared', name: t.shared }, ...branches]}
                            />
                        )}
                    />
                )}
            </Stack>
            {notice && !adding && <Toast severity={problem ? 'warning' : 'success'}>{t[notice]}</Toast>}
            {state.status === 'loading' ? (
                <AdminLoading />
            ) : state.status === 'failed' ? (
                <AdminReadFailure {...props} error={state.error} retry={retry} />
            ) : !rows.length ? (
                <Paper className="directory-empty" variant="outlined">
                    {t.empty}
                </Paper>
            ) : (
                <AdminTable
                    label={t.title}
                    rowKey={r => r.id}
                    rows={rows}
                    columns={[
                        { key: 'email', label: 'Gmail', render: r => r.email },
                        {
                            key: 'branch',
                            label: t.branch,
                            render: r =>
                                r.branchId ? (branches.find(b => b.id === r.branchId)?.name ?? t.branch) : t.shared,
                        },
                        {
                            key: 'status',
                            label: t.status,
                            render: r => (
                                <Stack alignItems="start">
                                    <Chip
                                        size="small"
                                        label={t[r.status]}
                                        color={
                                            r.status === 'Active'
                                                ? 'success'
                                                : r.status === 'ReconnectRequired'
                                                  ? 'warning'
                                                  : 'default'
                                        }
                                    />
                                    {r.busy && <Typography variant="caption">{t.busy}</Typography>}
                                    {r.failure && r.status === 'Active' && (
                                        <Typography color="error" variant="caption">
                                            {t.temporary}
                                        </Typography>
                                    )}
                                </Stack>
                            ),
                        },
                        {
                            key: 'last',
                            label: t.last,
                            render: r => (r.lastSuccess ? new Date(r.lastSuccess).toLocaleString(language) : t.never),
                        },
                        {
                            key: 'actions',
                            label: '',
                            actions: true,
                            render: row => (
                                <IconButton
                                    aria-label={t.actions + row.email}
                                    disabled={busy}
                                    onClick={event => setMenu({ row, anchor: event.currentTarget })}
                                >
                                    <MoreVert />
                                </IconButton>
                            ),
                        },
                    ]}
                />
            )}
            <Menu anchorEl={menu?.anchor ?? null} open={!!menu} onClose={() => setMenu(undefined)}>
                {selected &&
                    actions.map(a => (
                        <MenuItem key={a} disabled={a === 'sync' && selected.busy} onClick={() => act(a)}>
                            {t[a]}
                        </MenuItem>
                    ))}
            </Menu>
            {adding && (
                <ConnectDialog
                    shared={shared}
                    branches={branches}
                    branchId={branchId}
                    busy={busy}
                    error={notice && t[notice]}
                    close={() => {
                        setAdding(false)
                        setNotice(undefined)
                    }}
                    start={(id, date) => void run(signal => authorize(org, id, date, signal), 'authorize')}
                />
            )}
            {history && (
                <SyncHistory {...props} row={history} revision={revision} close={() => setHistory(undefined)} />
            )}
            {disconnect && (
                <ConfirmationDialog
                    open
                    title={t.disconnect}
                    description={disconnect.email + ' · ' + t.confirm}
                    pending={busy}
                    onCancel={() => setDisconnect(undefined)}
                    onConfirm={() => {
                        setDisconnect(undefined)
                        void run(signal => changeInbox(org, disconnect, 'disconnect', signal), 'disconnect')
                    }}
                />
            )}
        </Stack>
    )
}
