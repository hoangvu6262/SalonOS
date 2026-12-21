import { Toast } from '@/components/Toast/Toast'
import { useCallback, useState } from 'react'
import { Button, Chip, Paper, Stack, Typography } from '@mui/material'
import AddRounded from '@mui/icons-material/AddRounded'
import BlockRounded from '@mui/icons-material/BlockRounded'
import EditOutlined from '@mui/icons-material/EditOutlined'
import HistoryRounded from '@mui/icons-material/HistoryRounded'
import PlaylistAddRounded from '@mui/icons-material/PlaylistAddRounded'
import SearchRounded from '@mui/icons-material/SearchRounded'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { employmentTypes, listPayrollCodes, retirePayrollCode } from '@/api/payrollCodes'
import { AdminTable } from '@/components/AdminTable/AdminTable'
import { RowAction } from '@/components/RowAction/RowAction'
import { InputField } from '@/components/InputField/InputField'
import { AdminLoading, AdminReadFailure } from '@/features/administration/components/AdminState/AdminState'
import { ConfirmationDialog } from '@/features/administration/components/ConfirmationDialog/ConfirmationDialog'
import type { AdminProps } from '@/features/administration/types/AdminProps'
import { PayrollCodeEditor } from '@/features/payrollCodes/components/PayrollCodeEditor/PayrollCodeEditor'
import { PayrollRateHistory } from '@/features/payrollCodes/components/PayrollRateHistory/PayrollRateHistory'
import { payrollError } from '@/locales/payrollCodes'
import { useAdminWrite } from '@/hooks/useAdminWrite'
import { usePayrollCodeCopy } from '@/hooks/usePayrollCodeCopy'
import { useScopedRead } from '@/hooks/useScopedRead'
import '@/assets/scss/Administration.scss'
import '@/assets/scss/PayrollCodes.scss'

type Selection = { mode: 'create' } | { mode: 'description' | 'revision' | 'history' | 'retire'; id: string }
const searchSchema = z.object({ query: z.string().trim() })

export function PayrollCodesPage(props: AdminProps) {
    const { t } = usePayrollCodeCopy()
    const { organizationId, organizationName } = props
    const [query, setQuery] = useState('')
    const [selection, setSelection] = useState<Selection>()
    const search = useForm({ resolver: zodResolver(searchSchema), defaultValues: { query: '' } })
    const { ref, ...input } = search.register('query')
    const load = useCallback(
        (signal: AbortSignal) => listPayrollCodes(organizationId, query, signal),
        [organizationId, query]
    )
    const { state, retry, reloading } = useScopedRead(JSON.stringify([organizationId, query]), load)
    const write = useAdminWrite(props)
    const items = state.status === 'ready' ? state.data : []
    const selected = selection && 'id' in selection ? items.find(item => item.id === selection.id) : undefined
    const editing =
        selection?.mode === 'create' ||
        (selected && (selection?.mode === 'description' || selection?.mode === 'revision'))
    const close = () => setSelection(undefined)

    return (
        <Stack spacing={2}>
            <header className="admin-heading app-shell__page-heading">
                <div>
                    <Typography className="app-shell__title" component="h1">
                        {t('title')}
                    </Typography>
                    <Typography variant="body2" color="text.secondary">
                        {t('summary').replace('{organization}', organizationName)}
                    </Typography>
                </div>
                <Button
                    variant="contained"
                    disableElevation
                    startIcon={<AddRounded />}
                    onClick={() => setSelection({ mode: 'create' })}
                >
                    {t('create')}
                </Button>
            </header>
            <form className="payroll-codes-search" onSubmit={search.handleSubmit(value => setQuery(value.query))}>
                <InputField {...input} inputRef={ref} type="search" label={t('search')} />
                <Button type="submit" variant="outlined" startIcon={<SearchRounded />}>
                    {t('submitSearch')}
                </Button>
                {query && (
                    <Button
                        type="button"
                        onClick={() => {
                            search.reset()
                            setQuery('')
                        }}
                    >
                        {t('clearSearch')}
                    </Button>
                )}
            </form>
            {write.error && (
                <Toast
                    severity="error"
                    action={
                        write.reloadRequired && (
                            <Button
                                onClick={() => {
                                    retry()
                                    write.reset()
                                }}
                            >
                                {t('reload')}
                            </Button>
                        )
                    }
                >
                    {t(payrollError(write.error))}
                </Toast>
            )}
            {state.status === 'loading' && <AdminLoading />}
            {state.status === 'failed' && <AdminReadFailure {...props} error={state.error} retry={retry} />}
            {state.status === 'ready' &&
                (items.length ? (
                    <AdminTable
                        label={t('title')}
                        rows={items}
                        rowKey={row => row.id}
                        columns={[
                            { key: 'code', label: t('code'), render: row => row.code },
                            {
                                key: 'description',
                                label: t('description'),
                                render: row => row.description || t('emptyValue'),
                            },
                            {
                                key: 'type',
                                label: t('employmentType'),
                                render: row =>
                                    t(row.employmentType === employmentTypes.fullTime ? 'fullTime' : 'partTime'),
                            },
                            {
                                key: 'amount',
                                label: t('configuredRate'),
                                render: row =>
                                    (row.latestRate.monthlyAmount ?? row.latestRate.hourlyAmount) +
                                    ' ' +
                                    row.latestRate.currency,
                            },
                            { key: 'date', label: t('effectiveFrom'), render: row => row.latestRate.effectiveFrom },
                            {
                                key: 'status',
                                label: t('status'),
                                render: row => (
                                    <Chip
                                        size="small"
                                        variant="outlined"
                                        color={row.isActive ? 'success' : 'default'}
                                        label={t(row.isActive ? 'active' : 'retired')}
                                    />
                                ),
                            },
                            {
                                key: 'actions',
                                label: t('actions'),
                                actions: true,
                                render: row => (
                                    <div className="admin-row-actions">
                                        {row.isActive && (
                                            <>
                                                <RowAction
                                                    label={t('edit')}
                                                    onClick={() => setSelection({ mode: 'description', id: row.id })}
                                                >
                                                    <EditOutlined fontSize="small" />
                                                </RowAction>
                                                <RowAction
                                                    label={t('revision')}
                                                    onClick={() => setSelection({ mode: 'revision', id: row.id })}
                                                >
                                                    <PlaylistAddRounded fontSize="small" />
                                                </RowAction>
                                            </>
                                        )}
                                        <RowAction
                                            label={t('history')}
                                            onClick={() => setSelection({ mode: 'history', id: row.id })}
                                        >
                                            <HistoryRounded fontSize="small" />
                                        </RowAction>
                                        {row.isActive && (
                                            <RowAction
                                                label={t('retire')}
                                                destructive
                                                disabled={reloading || write.pending || !!write.reloadRequired}
                                                onClick={() => setSelection({ mode: 'retire', id: row.id })}
                                            >
                                                <BlockRounded fontSize="small" />
                                            </RowAction>
                                        )}
                                    </div>
                                ),
                            },
                        ]}
                    />
                ) : (
                    <Paper variant="outlined" className="payroll-code-empty">
                        <Typography>{t(query ? 'noMatches' : 'empty')}</Typography>
                    </Paper>
                ))}
            {editing && selection && selection.mode !== 'retire' && selection.mode !== 'history' && (
                <PayrollCodeEditor
                    key={selection.mode + (selected?.id ?? '')}
                    {...props}
                    mode={selection.mode}
                    code={selected}
                    onClose={close}
                    reloading={reloading}
                    reload={retry}
                />
            )}
            {selected && selection?.mode === 'history' && (
                <PayrollRateHistory {...props} code={selected} onClose={close} />
            )}
            <ConfirmationDialog
                open={!!selected && selection?.mode === 'retire'}
                title={t('retire')}
                description={selected ? t('retireDescription').replace('{code}', selected.code) : ''}
                pending={write.pending}
                confirmLabel={t('retire')}
                onCancel={close}
                onConfirm={() =>
                    selected &&
                    void write.run(
                        () => retirePayrollCode(organizationId, selected),
                        () => {
                            close()
                            retry()
                        },
                        close
                    )
                }
            />
        </Stack>
    )
}
