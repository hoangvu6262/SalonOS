import type { z } from 'zod'
import { useState, useCallback, useReducer } from 'react'
import { useGmailAction } from '@/hooks/useGmailAction'
import { Button, Chip, Menu, MenuItem, Stack, Typography, Paper } from '@mui/material'
import MoreVert from '@mui/icons-material/MoreVert'
import AddRounded from '@mui/icons-material/AddRounded'
import { useForm, Controller, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import {
    type Inbox,
    type Action,
    readRoutingMailboxes,
    type RoutingMailbox,
    type Mailbox,
    readBookingInboxes,
    authorize,
    readInboxes,
    changeInbox,
    statuses,
} from '@/api/gmail'
import { BookingEmails } from '@/features/gmail/components/BookingEmails/BookingEmails'
import { RoutingDialog } from '@/features/gmail/components/RoutingDialog/RoutingDialog'
import type { Branch, Access } from '@/api/access'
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

type Row = Mailbox & { inbox?: Inbox; routing?: RoutingMailbox; bookings?: Mailbox }
type Props = AdminProps & { branches: Branch[]; branchId: string | null; branchAccess?: Access }
export function GmailPage({ branches, branchId, branchAccess, ...props }: Props) {
    const { language } = useLanguage()
    const t = gmailMessages[language]
    const org = props.organizationId
    const shared = can(props.organizationAccess, grants.gmail)
    const sharedBookings = can(props.organizationAccess, grants.gmailBookings)
    const viewBookings = sharedBookings || can(branchAccess, grants.gmailBookings)
    const bookingScope = sharedBookings ? null : branchId
    const sharedRouting = can(props.organizationAccess, grants.gmailRouting)
    const configure = shared || can(branchAccess, grants.gmail)
    const route = sharedRouting || can(branchAccess, grants.gmailRouting)
    const scope = shared ? null : branchId
    const routingScope = sharedRouting ? null : branchId
    const load = useCallback(
        async (signal: AbortSignal) => {
            const [inboxes, mailboxes, bookingInboxes] = await Promise.all([
                configure ? readInboxes(org, scope, signal) : [],
                route ? readRoutingMailboxes(org, routingScope, signal) : [],
                viewBookings ? readBookingInboxes(org, bookingScope, signal) : [],
            ])
            const merged = new Map<string, Row>()
            for (const inbox of inboxes) merged.set(inbox.id, { ...inbox, inbox })
            for (const routing of mailboxes) merged.set(routing.id, { ...routing, ...merged.get(routing.id), routing })
            for (const bookings of bookingInboxes)
                merged.set(bookings.id, { ...bookings, ...merged.get(bookings.id), bookings })
            return [...merged.values()]
        },
        [org, scope, routingScope, bookingScope, configure, route, viewBookings]
    )
    const [revision, refresh] = useReducer((value: number) => value + 1, 0)
    const { state, retry } = useScopedRead(
        JSON.stringify([org, scope, routingScope, bookingScope, configure, route, viewBookings]),
        load,
        undefined,
        revision
    )
    useNotificationRefresh(refresh, org, shared || sharedRouting || sharedBookings ? null : branchId)
    const [bookings, setBookings] = useState<Mailbox>()
    const [editor, setEditor] = useState<RoutingMailbox>()
    const [adding, setAdding] = useState(false)
    const [history, setHistory] = useState<Inbox>()
    const [disconnect, setDisconnect] = useState<Inbox>()
    const [menu, setMenu] = useState<{ row: Row; anchor: HTMLElement }>()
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
                      (!status || status === r.inbox?.status) &&
                      (!branch || branch === (r.branchId ?? 'shared'))
              )
            : []
    function act(action: Action | 'history') {
        const row = menu?.row.inbox
        if (!row) return
        setMenu(undefined)
        if (action === 'history') setHistory(row)
        else if (action === 'disconnect') setDisconnect(row)
        else void run(signal => changeInbox(org, row, action, signal), action)
    }
    const problem =
        notice === 'error' || notice === 'configuration' || notice === 'failedConsent' || notice === 'revocation'
    const selected = menu?.row.inbox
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
                {configure && (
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
                )}
            </header>
            <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}>
                <InputField {...search} inputRef={ref} label={t.search} type="search" />
                {configure && (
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
                )}
                {(shared || sharedRouting || sharedBookings) && (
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
                    columns={(
                        [
                            {
                                key: 'email',
                                label: 'Gmail',
                                render: r => (
                                    <Stack alignItems="start">
                                        <Typography variant="body2">{r.email}</Typography>
                                        {r.routing && (
                                            <Typography variant="caption" color="text.secondary">
                                                {r.routing.configured ? t.configured : t.setup}
                                            </Typography>
                                        )}
                                    </Stack>
                                ),
                            },
                            {
                                key: 'branch',
                                label: t.branch,
                                render: r =>
                                    r.branchId ? (branches.find(b => b.id === r.branchId)?.name ?? t.branch) : t.shared,
                            },
                            {
                                key: 'status',
                                label: t.status,
                                render: r =>
                                    r.inbox && (
                                        <Stack alignItems="start">
                                            <Chip
                                                size="small"
                                                label={t[r.inbox.status]}
                                                color={
                                                    r.inbox.status === 'Active'
                                                        ? 'success'
                                                        : r.inbox.status === 'ReconnectRequired'
                                                          ? 'warning'
                                                          : 'default'
                                                }
                                            />
                                            {r.inbox.busy && <Typography variant="caption">{t.busy}</Typography>}
                                            {r.inbox.failure && r.inbox.status === 'Active' && (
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
                                render: r =>
                                    r.inbox &&
                                    (r.inbox.lastSuccess
                                        ? new Date(r.inbox.lastSuccess).toLocaleString(language)
                                        : t.never),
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
                        ] satisfies React.ComponentProps<typeof AdminTable<Row>>['columns']
                    ).filter(c => configure || (c.key !== 'status' && c.key !== 'last'))}
                />
            )}
            <Menu anchorEl={menu?.anchor ?? null} open={!!menu} onClose={() => setMenu(undefined)}>
                {menu?.row.bookings && (
                    <MenuItem
                        onClick={() => {
                            setBookings(menu.row.bookings)
                            setMenu(undefined)
                        }}
                    >
                        {t.bookings}
                    </MenuItem>
                )}
                {menu?.row.routing && (
                    <MenuItem
                        onClick={() => {
                            setEditor(menu.row.routing)
                            setMenu(undefined)
                        }}
                    >
                        {t.routing}
                    </MenuItem>
                )}
                {selected &&
                    actions.map(a => (
                        <MenuItem key={a} disabled={a === 'sync' && selected.busy} onClick={() => act(a)}>
                            {t[a]}
                        </MenuItem>
                    ))}
            </Menu>
            {bookings && state.status === 'ready' && state.data.some(r => r.bookings?.id === bookings.id) && (
                <BookingEmails {...props} row={bookings} revision={revision} close={() => setBookings(undefined)} />
            )}
            {editor && (
                <RoutingDialog
                    org={org}
                    row={editor}
                    branch={
                        editor.branchId ? (branches.find(b => b.id === editor.branchId)?.name ?? t.branch) : t.shared
                    }
                    close={() => setEditor(undefined)}
                    saved={() => {
                        setEditor(undefined)
                        setNotice('saved')
                        retry()
                    }}
                />
            )}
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
