import { Toast } from '@/components/Toast/Toast'
import { useCallback, useState } from 'react'
import { Button, Chip, Paper, Stack, Tab, Tabs, Typography } from '@mui/material'
import CreditCardOutlined from '@mui/icons-material/CreditCardOutlined'
import PeopleOutlineRounded from '@mui/icons-material/PeopleOutlineRounded'
import SearchRounded from '@mui/icons-material/SearchRounded'
import SearchOffRounded from '@mui/icons-material/SearchOffRounded'
import AddRounded from '@mui/icons-material/AddRounded'
import BlockRounded from '@mui/icons-material/BlockRounded'
import CheckCircleOutlined from '@mui/icons-material/CheckCircleOutlined'
import EditOutlined from '@mui/icons-material/EditOutlined'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { listCatalog, toggleCatalogEntry, type CatalogKind, type CatalogRow } from '@/api/catalogs'
import { AdminTable } from '@/components/AdminTable/AdminTable'
import { InputField } from '@/components/InputField/InputField'
import { RowAction } from '@/components/RowAction/RowAction'
import { can, grants } from '@/features/access/utils/capabilities'
import { AdminLoading, AdminReadFailure } from '@/features/administration/components/AdminState/AdminState'
import { ConfirmationDialog } from '@/features/administration/components/ConfirmationDialog/ConfirmationDialog'
import type { AdminProps } from '@/features/administration/types/AdminProps'
import { CatalogEditor } from '@/features/catalogs/components/CatalogEditor/CatalogEditor'
import { searchSchema } from '@/features/catalogs/schemas/catalogForms'
import { useScopedRead } from '@/hooks/useScopedRead'
import { useAdminWrite } from '@/hooks/useAdminWrite'
import { useCatalogCopy } from '@/hooks/useCatalogCopy'
import { catalogError } from '@/locales/catalogs'
import { workspaceMessages } from '@/locales/workspace'
import '@/assets/scss/Administration.scss'
import '@/assets/scss/Catalogs.scss'

type Props = AdminProps & { branchId?: string }
type Selection = { mode: 'create' } | { mode: 'edit' | 'toggle'; id: string }

export function CatalogsPage(props: Props) {
    const [kind, setKind] = useState<CatalogKind>('paymentMethods')
    const { language, t } = useCatalogCopy()
    const title = workspaceMessages[language].catalogs
    const manage = can(props.organizationAccess, grants.catalogsManage)
    return (
        <Stack spacing={2}>
            <Typography className="app-shell__title app-shell__page-heading" component="h1">
                {title}
            </Typography>
            <Tabs
                value={kind}
                onChange={(_, next: CatalogKind) => setKind(next)}
                aria-label={title}
                className="catalog-tabs"
            >
                <Tab
                    value="paymentMethods"
                    icon={<CreditCardOutlined fontSize="small" />}
                    iconPosition="start"
                    label={t('paymentMethods')}
                />
                <Tab
                    value="customerSources"
                    icon={<PeopleOutlineRounded fontSize="small" />}
                    iconPosition="start"
                    label={t('customerSources')}
                />
            </Tabs>
            <CatalogList key={JSON.stringify([kind, manage])} {...props} kind={kind} manage={manage} />
        </Stack>
    )
}

function CatalogList({ kind, manage, branchId, ...props }: Props & { kind: CatalogKind; manage: boolean }) {
    const { t } = useCatalogCopy()
    const { organizationId } = props
    const [query, setQuery] = useState('')
    const [selection, setSelection] = useState<Selection>()
    const search = useForm({ resolver: zodResolver(searchSchema), defaultValues: { query: '' } })
    const { ref, ...input } = search.register('query')
    const load = useCallback(
        (signal: AbortSignal) =>
            listCatalog(organizationId, kind, manage ? { includeInactive: true } : { branchId }, query, signal),
        [organizationId, kind, manage, branchId, query]
    )
    const { state, retry, reloading } = useScopedRead(
        JSON.stringify([organizationId, branchId, kind, manage, query]),
        load
    )
    const write = useAdminWrite(props)
    const rows = state.status === 'ready' ? state.data : []
    const selected = selection && 'id' in selection ? rows.find(row => row.id === selection.id) : undefined
    const close = () => setSelection(undefined)
    const blocked = reloading || write.pending || !!write.reloadRequired
    const toggle = selected?.isActive ? 'deactivate' : 'reactivate'
    const EmptyIcon = query ? SearchOffRounded : kind === 'paymentMethods' ? CreditCardOutlined : PeopleOutlineRounded
    function actions(row: CatalogRow) {
        return (
            <div className="admin-row-actions">
                <RowAction
                    label={t('edit')}
                    disabled={blocked}
                    onClick={() => setSelection({ mode: 'edit', id: row.id })}
                >
                    <EditOutlined fontSize="small" />
                </RowAction>
                <RowAction
                    label={t(row.isActive ? 'deactivate' : 'reactivate')}
                    disabled={blocked}
                    destructive={row.isActive}
                    onClick={() => setSelection({ mode: 'toggle', id: row.id })}
                >
                    {row.isActive ? <BlockRounded fontSize="small" /> : <CheckCircleOutlined fontSize="small" />}
                </RowAction>
            </div>
        )
    }

    return (
        <Stack spacing={2}>
            <header className="admin-heading catalog-toolbar">
                <form className="catalog-search" onSubmit={search.handleSubmit(value => setQuery(value.query))}>
                    <InputField {...input} inputRef={ref} type="search" label={t('searchLabel')} />
                    <Button type="submit" variant="outlined" startIcon={<SearchRounded />}>
                        {t('search')}
                    </Button>
                    {query && (
                        <Button
                            type="button"
                            onClick={() => {
                                search.reset()
                                setQuery('')
                            }}
                        >
                            {t('clear')}
                        </Button>
                    )}
                </form>
                {manage && (
                    <Button
                        variant="contained"
                        startIcon={<AddRounded />}
                        disabled={blocked}
                        onClick={() => setSelection({ mode: 'create' })}
                    >
                        {t(kind === 'paymentMethods' ? 'addPayment' : 'addSource')}
                    </Button>
                )}
            </header>
            {write.error && (
                <Toast
                    severity="error"
                    action={
                        <Button
                            onClick={() => {
                                write.reset()
                                retry()
                            }}
                        >
                            {t('retry')}
                        </Button>
                    }
                >
                    {t(catalogError(write.error))}
                </Toast>
            )}
            {state.status === 'loading' && <AdminLoading />}
            {state.status === 'failed' && <AdminReadFailure {...props} error={state.error} retry={retry} />}
            {state.status === 'ready' &&
                (rows.length ? (
                    <AdminTable<CatalogRow>
                        label={t(kind)}
                        rows={rows}
                        rowKey={row => row.id}
                        columns={[
                            { key: 'name', label: t('name'), render: row => row.name },
                            ...(kind === 'customerSources'
                                ? [
                                      {
                                          key: 'fixedFee',
                                          label: t('fixedFee'),
                                          render: (row: CatalogRow) =>
                                              'fixedFee' in row
                                                  ? [row.fixedFee, row.currency].filter(Boolean).join(' ')
                                                  : null,
                                      },
                                  ]
                                : []),
                            { key: 'percentage', label: t('percentage'), render: row => row.percentage + '%' },
                            { key: 'note', label: t('note'), render: row => row.note },
                            {
                                key: 'status',
                                label: t('status'),
                                render: row => (
                                    <Chip
                                        size="small"
                                        color={row.isActive ? 'success' : 'default'}
                                        label={t(row.isActive ? 'active' : 'inactive')}
                                    />
                                ),
                            },
                            ...(manage
                                ? [{ key: 'actions', label: t('rowActions'), actions: true, render: actions }]
                                : []),
                        ]}
                    />
                ) : (
                    <Paper variant="outlined" className="catalog-empty" role="status">
                        <span>
                            <EmptyIcon />
                        </span>
                        <Typography fontWeight={600}>
                            {t(query ? 'noMatches' : kind === 'paymentMethods' ? 'emptyPayments' : 'emptySources')}
                        </Typography>
                    </Paper>
                ))}
            {manage && (selection?.mode === 'create' || (selection?.mode === 'edit' && selected)) && (
                <CatalogEditor
                    {...props}
                    item={selected}
                    kind={kind}
                    reloading={reloading}
                    onClose={close}
                    reload={retry}
                />
            )}
            {manage && selected && selection?.mode === 'toggle' && (
                <ConfirmationDialog
                    open
                    title={t(toggle)}
                    description={t(selected.isActive ? 'stopUsing' : 'startUsing').replace(
                        '{name}',
                        () => selected.name
                    )}
                    confirmLabel={t(toggle)}
                    pending={write.pending}
                    onCancel={close}
                    onConfirm={() =>
                        void write.run(
                            () => toggleCatalogEntry(organizationId, kind, selected),
                            () => {
                                close()
                                retry()
                            },
                            close
                        )
                    }
                />
            )}
        </Stack>
    )
}
