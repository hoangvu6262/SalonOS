import { Toast } from '@/components/Toast/Toast'
import { useCallback, useId, useState } from 'react'
import { Button, Chip, Paper, Stack, Typography } from '@mui/material'
import AddRounded from '@mui/icons-material/AddRounded'
import { InvitationToken } from '@/features/employees/components/InvitationToken/InvitationToken'
import SearchRounded from '@mui/icons-material/SearchRounded'
import ManageAccountsOutlined from '@mui/icons-material/ManageAccountsOutlined'
import { Controller, useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { branches, type Branch } from '@/api/access'
import { createEmployee, listEmployees, type CreatedEmployee } from '@/api/employees'
import { useActivePayrollCodes } from '@/hooks/useActivePayrollCodes'
import { AdminTable } from '@/components/AdminTable/AdminTable'
import { RowAction } from '@/components/RowAction/RowAction'
import { DateField } from '@/components/DateField/DateField'
import { InputField } from '@/components/InputField/InputField'
import { Modal } from '@/components/Modal/Modal'
import { SelectField } from '@/components/SelectField/SelectField'
import { AdminLoading, AdminReadFailure } from '@/features/administration/components/AdminState/AdminState'
import type { AdminProps } from '@/features/administration/types/AdminProps'
import { employeeFormSchema, toNewEmployee, type EmployeeForm } from '@/features/employees/schemas/employeeForm'
import { can, grants } from '@/features/access/utils/capabilities'
import { useEmployeeCopy } from '@/hooks/useEmployeeCopy'
import { useScopedRead } from '@/hooks/useScopedRead'
import { EmployeeDetails } from '@/features/employees/components/EmployeeDetails/EmployeeDetails'
import '@/assets/scss/Administration.scss'
import '@/assets/scss/Directory.scss'
import '@/assets/scss/Employees.scss'

const searchSchema = z.object({ query: z.string().trim() })

export function EmployeesPage(props: AdminProps) {
    const { t } = useEmployeeCopy()
    const [query, setQuery] = useState('')
    const [creating, setCreating] = useState(false)
    const [selectedId, setSelectedId] = useState<string>()
    const search = useForm({ resolver: zodResolver(searchSchema), defaultValues: { query: '' } })
    const { ref, ...searchInput } = search.register('query')
    const load = useCallback(
        (signal: AbortSignal) =>
            Promise.all([listEmployees(props.organizationId, query, signal), branches(props.organizationId, signal)]),
        [props.organizationId, query]
    )
    const { state, retry } = useScopedRead(JSON.stringify([props.organizationId, query]), load)
    const data = state.status === 'ready' ? state.data : undefined
    const items = data?.[0] ?? []
    const selected = items.find(item => item.id === selectedId)
    const mayCreate =
        can(props.organizationAccess, grants.employeeAdd) &&
        can(props.organizationAccess, grants.employeeCompensationEdit) &&
        can(props.organizationAccess, grants.payrollCodes)

    return (
        <Stack spacing={2}>
            <header className="admin-heading app-shell__page-heading">
                <div>
                    <Typography className="app-shell__title" component="h1">
                        {t('title')}
                    </Typography>
                    <Typography variant="body2" color="text.secondary">
                        {t('summary').replace('{organization}', props.organizationName)}
                    </Typography>
                </div>
                {mayCreate && (
                    <Button variant="contained" startIcon={<AddRounded />} onClick={() => setCreating(true)}>
                        {t('create')}
                    </Button>
                )}
            </header>
            <form className="directory-search" onSubmit={search.handleSubmit(value => setQuery(value.query))}>
                <InputField {...searchInput} inputRef={ref} type="search" label={t('search')} />
                <Button type="submit" variant="outlined" startIcon={<SearchRounded />}>
                    {t('searchAction')}
                </Button>
            </form>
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
                                key: 'employee',
                                label: t('employee'),
                                render: row => (
                                    <>
                                        <strong>{row.fullName}</strong>
                                        <br />
                                        <small>{row.email}</small>
                                    </>
                                ),
                            },
                            { key: 'contact', label: t('contact'), render: row => row.phone },
                            {
                                key: 'branches',
                                label: t('branches'),
                                render: row => row.branches.map(item => item.branchName).join(', '),
                            },
                            {
                                key: 'status',
                                label: t('status'),
                                render: row => (
                                    <Chip
                                        size="small"
                                        variant="outlined"
                                        color={row.terminationDate ? 'default' : 'success'}
                                        label={t(row.terminationDate ? 'terminated' : 'active')}
                                    />
                                ),
                            },
                            {
                                key: 'actions',
                                label: t('actions'),
                                actions: true,
                                render: row => (
                                    <RowAction label={t('manage')} onClick={() => setSelectedId(row.id)}>
                                        <ManageAccountsOutlined fontSize="small" />
                                    </RowAction>
                                ),
                            },
                        ]}
                    />
                ) : (
                    <Paper variant="outlined" className="directory-empty">
                        <Typography>{t(query ? 'noMatches' : 'empty')}</Typography>
                    </Paper>
                ))}
            {creating && mayCreate && data && (
                <EmployeeEditor
                    {...props}
                    branchOptions={data[1]}
                    onClose={() => setCreating(false)}
                    onSaved={() => {
                        setCreating(false)
                        retry()
                    }}
                />
            )}
            {selected && data && (
                <EmployeeDetails
                    {...props}
                    employee={selected}
                    branchOptions={data[1]}
                    onClose={() => setSelectedId(undefined)}
                    reload={retry}
                />
            )}
        </Stack>
    )
}

function EmployeeEditor({
    organizationId,
    branchOptions,
    refresh,
    recheck,
    onClose,
    onSaved,
}: AdminProps & { branchOptions: Branch[]; onClose: () => void; onSaved: () => void }) {
    const { t } = useEmployeeCopy()
    const { codes: payrollCodes, state, retry } = useActivePayrollCodes(organizationId, true)
    const formId = useId()
    const [pending, setPending] = useState(false)
    const [failed, setFailed] = useState(false)
    const [created, setCreated] = useState<CreatedEmployee>()
    const form = useForm<EmployeeForm>({
        resolver: zodResolver(employeeFormSchema),
        defaultValues: {
            email: '',
            fullName: '',
            phone: '',
            startDate: '',
            branchId: '',
            payrollCodeId: '',
            travelAllowance: '0',
        },
    })
    const selectedCode = useWatch({ control: form.control, name: 'payrollCodeId' })
    const allowanceCurrency = payrollCodes.find(item => item.id === selectedCode)?.latestRate.currency
    const feedback = (name: keyof EmployeeForm) => {
        const message = form.formState.errors[name]?.message
        return message && Object.hasOwn({ required: 1, emailInvalid: 1, tooLong: 1, amountInvalid: 1 }, message)
            ? t(message as 'required' | 'emailInvalid' | 'tooLong' | 'amountInvalid')
            : undefined
    }
    const input = (name: keyof EmployeeForm, label: Parameters<typeof t>[0], type = 'text') => {
        const { ref, ...field } = form.register(name)
        const message = feedback(name)
        return (
            <InputField
                currency={name === 'travelAllowance' ? allowanceCurrency : undefined}
                {...field}
                inputRef={ref}
                type={type}
                label={t(label)}
                error={!!message}
                helperText={message}
            />
        )
    }
    const submit = form.handleSubmit(async value => {
        const payroll = payrollCodes.find(code => code.id === value.payrollCodeId)
        if (!payroll) return
        setPending(true)
        setFailed(false)
        try {
            const response = await createEmployee(organizationId, toNewEmployee(value, payroll.latestRate.id))
            setCreated(response.data.data)
        } catch {
            setFailed(true)
        } finally {
            setPending(false)
        }
    })
    if (created)
        return (
            <Modal
                open
                title={t('invitation')}
                closeLabel={t('close')}
                onClose={onSaved}
                actions={<Button onClick={onSaved}>{t('close')}</Button>}
            >
                <Stack spacing={2}>
                    <Toast severity="success">{t('employeeCreated')}</Toast>
                    <Typography>
                        {created.employee.code} · {created.employee.fullName}
                    </Typography>
                    <InvitationToken token={created.invitationToken} />
                </Stack>
            </Modal>
        )
    return (
        <Modal
            open
            size="wide"
            title={t('create')}
            closeLabel={t('close')}
            onClose={onClose}
            busy={pending}
            actions={
                <>
                    <Button onClick={onClose}>{t('cancel')}</Button>
                    <Button type="submit" form={formId} variant="contained" disabled={pending || !payrollCodes.length}>
                        {t('save')}
                    </Button>
                </>
            }
        >
            {state.status === 'loading' && <AdminLoading />}
            {state.status === 'failed' && (
                <AdminReadFailure refresh={refresh} recheck={recheck} error={state.error} retry={retry} />
            )}
            <Stack id={formId} component="form" onSubmit={submit} noValidate spacing={2}>
                <div className="employee-form-grid">
                    {input('fullName', 'fullName')}
                    {input('email', 'email', 'email')}
                    {input('phone', 'phone', 'tel')}
                    <Controller
                        control={form.control}
                        name="startDate"
                        render={({ field }) => (
                            <DateField
                                label={t('startDate')}
                                value={field.value}
                                onChange={field.onChange}
                                onBlur={field.onBlur}
                                inputRef={field.ref}
                                error={!!feedback('startDate')}
                                helperText={feedback('startDate')}
                            />
                        )}
                    />
                </div>
                <div className="employee-form-grid">
                    <Controller
                        control={form.control}
                        name="branchId"
                        render={({ field }) => (
                            <SelectField
                                label={t('branch')}
                                options={branchOptions.map(item => ({ id: item.id, name: item.name }))}
                                placeholder={t('branch')}
                                value={field.value}
                                onChange={field.onChange}
                                onBlur={field.onBlur}
                                inputRef={field.ref}
                                error={!!feedback('branchId')}
                                helperText={feedback('branchId')}
                            />
                        )}
                    />
                    <Controller
                        control={form.control}
                        name="payrollCodeId"
                        render={({ field }) => (
                            <SelectField
                                label={t('payrollCode')}
                                disabled={!payrollCodes.length}
                                options={payrollCodes.map(item => ({ id: item.id, name: item.code }))}
                                placeholder={t('payrollCode')}
                                value={field.value}
                                onChange={field.onChange}
                                onBlur={field.onBlur}
                                inputRef={field.ref}
                                error={!!feedback('payrollCodeId')}
                                helperText={feedback('payrollCodeId')}
                            />
                        )}
                    />
                    {input('travelAllowance', 'travelAllowance')}
                </div>
                {failed && <Toast severity="error">{t('createFailed')}</Toast>}
            </Stack>
        </Modal>
    )
}
