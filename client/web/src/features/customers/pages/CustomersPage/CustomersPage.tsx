import { useState, useMemo, useCallback, useEffect } from 'react'
import { Stack, Paper, Typography, Button, Dialog, DialogTitle, DialogContent, DialogActions } from '@mui/material'
import SearchRounded from '@mui/icons-material/SearchRounded'
import AddRounded from '@mui/icons-material/AddRounded'
import { useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { customerApi } from '@/api/customers'
import { readCatalogEntry } from '@/api/catalogs'
import type { Access } from '@/api/access'
import { AdminTable } from '@/components/AdminTable/AdminTable'
import { Toast } from '@/components/Toast/Toast'
import { InputField } from '@/components/InputField/InputField'
import { can, grants } from '@/features/access/utils/capabilities'
import { AdminLoading, AdminReadFailure } from '@/features/administration/components/AdminState/AdminState'
import type { AdminProps } from '@/features/administration/types/AdminProps'
import { CustomerDialog } from '@/features/customers/components/CustomerDialog/CustomerDialog'
import { customerSearch } from '@/features/customers/schemas/customerForm'
import { useLanguage } from '@/hooks/useLanguage'
import { useScopedRead } from '@/hooks/useScopedRead'
import { customers } from '@/locales/customers'
import { workspaceMessages } from '@/locales/workspace'
import '@/assets/scss/Administration.scss'
import '@/assets/scss/Directory.scss'

const customerSearchDelayMs = 350
const missingValue = '—'
type Props = AdminProps & { access: Access; branchId: string }
export function CustomersPage(props: Props) {
    const { access, organizationId, branchId } = props
    const { language } = useLanguage()
    const t = customers[language]
    const title = workspaceMessages[language].customers
    const api = useMemo(() => customerApi(organizationId, branchId), [organizationId, branchId])
    const view = can(access, grants.customersView)
    const [query, setQuery] = useState('')
    const [creating, setCreating] = useState(false)
    const [selected, select] = useState('')
    const [saved, setSaved] = useState(0)
    const search = useForm({ resolver: zodResolver(customerSearch), defaultValues: { query: '' } })
    const term = useWatch({ control: search.control, name: 'query' })
    const { handleSubmit } = search
    const submitSearch = useMemo(() => handleSubmit(v => setQuery(v.query)), [handleSubmit])
    useEffect(() => {
        if (!view || term?.trim() === query) return
        const timer = window.setTimeout(() => void submitSearch(), customerSearchDelayMs)
        return () => window.clearTimeout(timer)
    }, [term, query, view, submitSearch])
    const { ref, ...input } = search.register('query')
    const load = useCallback(
        (signal: AbortSignal) => (view ? api.list(query, signal) : Promise.resolve([])),
        [api, query, view]
    )
    const { state, retry } = useScopedRead(JSON.stringify([organizationId, branchId, query, view]), load)
    const read = useCallback(
        async (signal: AbortSignal) => {
            if (!selected || !view) return null
            const row = await api.detail(selected, signal)
            const source =
                row.acquisitionSourceId && can(access, grants.catalogsView)
                    ? await readCatalogEntry(
                          organizationId,
                          'customerSources',
                          row.acquisitionSourceId,
                          branchId,
                          signal
                      )
                    : null
            return { ...row, source: source?.name }
        },
        [selected, api, view, access, organizationId, branchId]
    )
    const detail = useScopedRead(selected, read)
    const row = detail.state.status === 'ready' ? detail.state.data : null
    return (
        <Stack spacing={2}>
            <header className="admin-heading app-shell__page-heading customer-heading">
                <div>
                    <Typography className="app-shell__title" component="h1">
                        {title}
                    </Typography>
                    <Typography variant="body2" color="text.secondary">
                        {t.summary.replace('{organization}', props.organizationName)}
                    </Typography>
                </div>
                {can(access, grants.customersAdd) && (
                    <Button variant="contained" startIcon={<AddRounded />} onClick={() => setCreating(true)}>
                        {t.add}
                    </Button>
                )}
            </header>
            {saved > 0 && (
                <Toast severity="success" event={saved}>
                    {t.saved}
                </Toast>
            )}
            {view && (
                <>
                    <form className="directory-search" onSubmit={submitSearch}>
                        <InputField label={t.query} type="search" {...input} inputRef={ref} />
                        <Button type="submit" variant="outlined" startIcon={<SearchRounded />}>
                            {t.search}
                        </Button>
                    </form>
                    {state.status === 'loading' ? (
                        <AdminLoading />
                    ) : state.status === 'failed' ? (
                        <AdminReadFailure {...props} error={state.error} retry={retry} />
                    ) : state.data.length === 0 ? (
                        <Paper variant="outlined" className="directory-empty" role="status">
                            <Typography>{query ? t.empty : t.initial}</Typography>
                        </Paper>
                    ) : (
                        <AdminTable
                            label={title}
                            rows={state.data}
                            rowKey={r => r.id}
                            columns={[
                                {
                                    key: 'name',
                                    label: t.name,
                                    render: r => (
                                        <Button className="customer-name" onClick={() => select(r.id)}>
                                            {r.fullName}
                                        </Button>
                                    ),
                                },
                                { key: 'code', label: t.code, render: r => r.code },
                                { key: 'phone', label: t.phone, render: r => r.phone || missingValue },
                                { key: 'email', label: t.email, render: r => r.email || missingValue },
                                {
                                    key: 'staff',
                                    label: t.staff,
                                    render: r => r.responsibleEmployees.map(e => e.fullName).join(', ') || missingValue,
                                },
                            ]}
                        />
                    )}
                    {selected && (
                        <Dialog open onClose={() => select('')} fullWidth>
                            <DialogTitle>{t.detail}</DialogTitle>
                            <DialogContent>
                                {detail.state.status === 'failed' ? (
                                    <AdminReadFailure {...props} error={detail.state.error} retry={detail.retry} />
                                ) : row ? (
                                    <Stack spacing={1}>
                                        <Typography variant="h6">
                                            {row.fullName} · {row.code}
                                        </Typography>
                                        {[
                                            row.phone,
                                            row.email,
                                            row.source,
                                            row.responsibleEmployees.map(e => e.fullName).join(', '),
                                        ].map(
                                            (value, i) =>
                                                value && (
                                                    <Typography key={i}>
                                                        <strong>{[t.phone, t.email, t.source, t.staff][i]}</strong> ·{' '}
                                                        {value}
                                                    </Typography>
                                                )
                                        )}
                                    </Stack>
                                ) : (
                                    <AdminLoading />
                                )}
                            </DialogContent>
                            <DialogActions>
                                <Button onClick={() => select('')}>{t.close}</Button>
                            </DialogActions>
                        </Dialog>
                    )}
                </>
            )}
            {creating && (
                <CustomerDialog
                    api={api}
                    access={access}
                    close={() => setCreating(false)}
                    saved={() => {
                        setCreating(false)
                        setSaved(n => n + 1)
                        setQuery('')
                        search.reset()
                        retry()
                    }}
                />
            )}
        </Stack>
    )
}
