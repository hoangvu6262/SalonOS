import ManageAccountsOutlined from '@mui/icons-material/ManageAccountsOutlined'
import PaymentsOutlined from '@mui/icons-material/PaymentsOutlined'
import StorefrontOutlined from '@mui/icons-material/StorefrontOutlined'
import BadgeOutlined from '@mui/icons-material/BadgeOutlined'
import { currencyLabel } from '@/utils/currency'
import { Toast } from '@/components/Toast/Toast'
import { useCallback, useEffect, useId, useState } from 'react'
import { Button, Paper, Stack, Tab, Tabs, Typography } from '@mui/material'
import { InvitationToken } from '@/features/employees/components/InvitationToken/InvitationToken'
import { Controller, useForm, useWatch } from 'react-hook-form'
import type { FieldValues, Path, UseFormReturn } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import type { Branch } from '@/api/access'
import {
    changeEmployeeBranches,
    changeEmployeeCompensation,
    readEmployeeCompensation,
    resendEmployeeInvitation,
    terminateEmployee,
    updateEmployee,
    type Employee,
} from '@/api/employees'
import { readPayrollRates } from '@/api/payrollCodes'
import { DateField } from '@/components/DateField/DateField'
import { InputField } from '@/components/InputField/InputField'
import { Modal } from '@/components/Modal/Modal'
import { SelectField } from '@/components/SelectField/SelectField'
import { ConfirmationDialog } from '@/features/administration/components/ConfirmationDialog/ConfirmationDialog'
import type { AdminProps } from '@/features/administration/types/AdminProps'
import { can, grants } from '@/features/access/utils/capabilities'
import { useAdminWrite } from '@/hooks/useAdminWrite'
import { AdminLoading, AdminReadFailure } from '@/features/administration/components/AdminState/AdminState'
import { useActivePayrollCodes } from '@/hooks/useActivePayrollCodes'
import { useEmployeeCopy } from '@/hooks/useEmployeeCopy'
import { useScopedRead } from '@/hooks/useScopedRead'

const profileSchema = z.object({
    fullName: z.string().trim().min(1, 'required').max(160, 'tooLong'),
    phone: z.string().trim().min(1, 'required').max(40, 'tooLong'),
})
function todayAt(branch?: Branch) {
    return new Intl.DateTimeFormat('sv-SE', { timeZone: branch?.timeZone }).format(new Date())
}
const branchSchema = (branches: Branch[]) =>
    z
        .object({ branchId: z.string().min(1, 'required'), effectiveFrom: z.iso.date('required') })
        .refine(value => value.effectiveFrom >= todayAt(branches.find(branch => branch.id === value.branchId)), {
            path: ['effectiveFrom'],
            message: 'beforeToday',
        })
type BranchChange = z.infer<ReturnType<typeof branchSchema>>
const compensationSchema = z.object({
    payrollCodeId: z.string().min(1, 'required'),
    revisionId: z.string().min(1, 'required'),
    effectiveFrom: z.string().min(1, 'required'),
    travelAllowance: z
        .string()
        .trim()
        .regex(/^\d+(\.\d{1,2})?$/, 'amountInvalid'),
})
const terminationSchema = z.object({ terminationDate: z.string().min(1, 'required') })

type Props = AdminProps & { employee: Employee; branchOptions: Branch[]; onClose: () => void; reload: () => void }

type EmployeeTab = 'profile' | 'branches' | 'compensation' | 'account'

export function EmployeeDetails({ employee, branchOptions, onClose, reload, ...props }: Props) {
    const { language, t } = useEmployeeCopy()
    const write = useAdminWrite(props)
    const formatDate = (date: string) => new Date(date).toLocaleDateString(language, { timeZone: 'UTC' })
    const startDate = formatDate(employee.startDate)
    const mayEdit = can(props.organizationAccess, grants.employeeEdit) && !employee.terminationDate
    const mayViewCompensation =
        can(props.organizationAccess, grants.employeeCompensationView) &&
        props.organizationAccess.enabledFeatures.includes('payroll')
    const mayEditCompensation =
        mayViewCompensation &&
        can(props.organizationAccess, grants.employeeCompensationEdit) &&
        can(props.organizationAccess, grants.payrollCodes) &&
        !employee.terminationDate
    const loadCompensation = useCallback(
        (signal: AbortSignal) =>
            mayViewCompensation
                ? readEmployeeCompensation(props.organizationId, employee.id, signal)
                : Promise.resolve([]),
        [employee.id, mayViewCompensation, props.organizationId]
    )
    const compensation = useScopedRead(
        JSON.stringify([props.organizationId, employee.id, mayViewCompensation]),
        loadCompensation
    )
    const profile = useForm({
        resolver: zodResolver(profileSchema),
        defaultValues: { fullName: employee.fullName, phone: employee.phone },
    })
    const firstAssignment = employee.branches.find(item => item.effectiveFrom === employee.startDate)
    const initialBranch = branchOptions.find(item => item.id === firstAssignment?.branchId)
    const canStartEarlier = mayEdit && employee.startDate > todayAt(initialBranch)
    const assignment = useForm({
        resolver: zodResolver(branchSchema(branchOptions)),
        defaultValues: {
            branchId: canStartEarlier ? (initialBranch?.id ?? '') : '',
            effectiveFrom: todayAt(initialBranch),
        },
    })
    const [selectedId, effectiveFrom] = useWatch({ control: assignment.control, name: ['branchId', 'effectiveFrom'] })
    const selectedBranch = branchOptions.find(item => item.id === selectedId)
    const today = todayAt(selectedBranch ?? initialBranch)
    const [confirmEarlier, setConfirmEarlier] = useState(false)
    const active = employee.branches.filter(
        item => item.effectiveFrom <= effectiveFrom && (!item.effectiveTo || item.effectiveTo >= effectiveFrom)
    )
    const unchanged = active.length === 1 && active[0].branchId === selectedId
    const nextDate = employee.branches
        .map(item => item.effectiveFrom)
        .filter(date => date > effectiveFrom)
        .sort()[0]
    const retainsTransfer =
        nextDate && !employee.branches.some(item => item.branchId === selectedId && item.effectiveFrom === nextDate)
    const latestCompensation = compensation.state.status === 'ready' ? compensation.state.data[0] : undefined
    const compensationForm = useForm({
        resolver: zodResolver(compensationSchema),
        values: {
            payrollCodeId: latestCompensation?.payrollCodeId ?? '',
            revisionId: latestCompensation?.revisionId ?? '',
            effectiveFrom: '',
            travelAllowance: String(latestCompensation?.travelAllowance ?? 0),
        },
    })
    const termination = useForm({ resolver: zodResolver(terminationSchema), defaultValues: { terminationDate: '' } })
    const [payrollCodeId, revisionId] = useWatch({
        control: compensationForm.control,
        name: ['payrollCodeId', 'revisionId'],
    })
    const [tab, setTab] = useState<EmployeeTab>('profile')
    const serverDateError = tab === 'branches' && write.fieldErrors?.effectiveFrom?.[0]
    const [terminateOpen, setTerminateOpen] = useState(false)
    const [invitationToken, setInvitationToken] = useState<string>()
    const payroll = useActivePayrollCodes(props.organizationId, tab === 'compensation' && mayEditCompensation)
    const activeCodeId = payroll.codes.find(code => code.id === payrollCodeId)?.id
    const loadRates = useCallback(
        (signal: AbortSignal) =>
            activeCodeId ? readPayrollRates(props.organizationId, activeCodeId, signal) : Promise.resolve([]),
        [props.organizationId, activeCodeId]
    )
    const revisions = useScopedRead(JSON.stringify([props.organizationId, activeCodeId]), loadRates)
    const rates = revisions.state.status === 'ready' ? revisions.state.data : []
    const selectedRate = rates.find(rate => rate.id === revisionId)
    useEffect(() => {
        if (!activeCodeId || revisions.state.status !== 'ready' || selectedRate) return
        compensationForm.setValue('revisionId', revisions.state.data[0]?.id ?? '')
    }, [activeCodeId, compensationForm, revisions.state, selectedRate])
    const saveAndReload = () => {
        reload()
        onClose()
    }
    const feedback = (
        form: typeof profile | typeof assignment | typeof compensationForm | typeof termination,
        name: string
    ) => {
        const message = (form.formState.errors as Record<string, { message?: string }>)[name]?.message
        if (message === 'required' || message === 'tooLong' || message === 'amountInvalid') return t(message)
        return undefined
    }
    function saveBranch(value: BranchChange, advanceStartDate = false) {
        if (value.effectiveFrom < employee.startDate && !advanceStartDate) {
            setConfirmEarlier(true)
            return
        }
        void write.run(
            () =>
                changeEmployeeBranches(props.organizationId, employee, {
                    effectiveFrom: value.effectiveFrom,
                    branchIds: [value.branchId],
                    ...(advanceStartDate && { advanceStartDate }),
                }),
            saveAndReload,
            () => setConfirmEarlier(false)
        )
    }
    const dateError =
        serverDateError === 'employees.assignment_outside_employment'
            ? t('outsideEmployment')
            : serverDateError === 'employees.assignment_in_past' ||
                assignment.formState.errors.effectiveFrom?.message === 'beforeToday'
              ? t('beforeToday').replace('{date}', formatDate(today))
              : feedback(assignment, 'effectiveFrom')
    function saveError() {
        if (write.error === 'employees.assignment_overlap') return t('overlap')
        if (write.error === 'employees.stale_version') return t('stale')
        if (write.fieldErrors?.branches) return t('invalidBranch')
        if (write.fieldErrors?.['compensation.revisionId']) return t('invalidRate')
        return t('saveFailed')
    }
    const profileId = useId(),
        branchId = useId(),
        compensationId = useId(),
        terminationId = useId()
    const compensationItems = compensation.state.status === 'ready' ? compensation.state.data : []
    return (
        <>
            <Modal
                open
                size="wide"
                className="employee-details-modal"
                title={`${t('manage')} · ${employee.code}`}
                closeLabel={t('close')}
                onClose={onClose}
                busy={write.pending}
                actions={<Button onClick={onClose}>{t('close')}</Button>}
            >
                <Stack spacing={2} className="employee-details">
                    <div>
                        <Typography variant="h6">{employee.fullName}</Typography>
                        <Typography color="text.secondary">
                            {employee.email} · {t('employmentStart').replace('{date}', startDate)}
                        </Typography>
                    </div>
                    {write.error && !(serverDateError && dateError) && <Toast severity="error">{saveError()}</Toast>}
                    <Tabs
                        value={tab}
                        onChange={(_, value: EmployeeTab) => {
                            write.reset()
                            setTab(value)
                        }}
                        aria-label={t('manage')}
                    >
                        <Tab value="profile" icon={<BadgeOutlined />} label={t('profile')} />
                        <Tab value="branches" icon={<StorefrontOutlined />} label={t('branches')} />
                        {mayViewCompensation && (
                            <Tab value="compensation" icon={<PaymentsOutlined />} label={t('compensation')} />
                        )}
                        {mayEdit && <Tab value="account" icon={<ManageAccountsOutlined />} label={t('account')} />}
                    </Tabs>
                    {tab === 'profile' && (
                        <section className="employee-tab-panel">
                            <Typography component="h3" variant="subtitle1" fontWeight={700}>
                                {t('profile')}
                            </Typography>
                            <Stack
                                id={profileId}
                                component="form"
                                spacing={2}
                                className="employee-section"
                                onSubmit={profile.handleSubmit(value => {
                                    if (!mayEdit) return
                                    void write.run(
                                        () => updateEmployee(props.organizationId, employee, value),
                                        saveAndReload
                                    )
                                })}
                            >
                                <div className="employee-form-grid">
                                    {field(
                                        profile,
                                        'fullName',
                                        t('fullName'),
                                        feedback(profile, 'fullName'),
                                        'text',
                                        !mayEdit
                                    )}
                                    {field(profile, 'phone', t('phone'), feedback(profile, 'phone'), 'text', !mayEdit)}
                                </div>
                                {mayEdit && (
                                    <Stack direction="row" spacing={1}>
                                        <Button type="submit" variant="contained" disabled={write.pending}>
                                            {t('updateProfile')}
                                        </Button>
                                        {canStartEarlier && (
                                            <Button
                                                type="button"
                                                variant="outlined"
                                                disabled={write.pending}
                                                onClick={() => {
                                                    write.reset()
                                                    setTab('branches')
                                                }}
                                            >
                                                {t('startEarlier')}
                                            </Button>
                                        )}
                                    </Stack>
                                )}
                            </Stack>
                        </section>
                    )}
                    {tab === 'branches' && (
                        <section className="employee-tab-panel">
                            <Typography component="h3" variant="subtitle1" fontWeight={700}>
                                {t('assignmentHistory')}
                            </Typography>
                            <Stack spacing={1} className="employee-history">
                                {employee.branches.map(item => (
                                    <Paper variant="outlined" key={item.id} className="employee-history-row">
                                        <strong>{item.branchName}</strong>
                                        <span>
                                            {formatDate(item.effectiveFrom)} →{' '}
                                            {item.effectiveTo
                                                ? formatDate(item.effectiveTo)
                                                : t(
                                                      item.effectiveFrom >
                                                          todayAt(
                                                              branchOptions.find(branch => branch.id === item.branchId)
                                                          )
                                                          ? 'future'
                                                          : 'noEndDate'
                                                  )}
                                        </span>
                                    </Paper>
                                ))}
                            </Stack>
                            {mayEdit && (
                                <Stack
                                    id={branchId}
                                    component="form"
                                    noValidate
                                    spacing={2}
                                    className="employee-section"
                                    onSubmit={assignment.handleSubmit(value => saveBranch(value))}
                                >
                                    <Typography component="h4" variant="subtitle2">
                                        {t('changeBranch')}
                                    </Typography>
                                    <div className="employee-form-grid">
                                        <Controller
                                            control={assignment.control}
                                            name="branchId"
                                            render={({ field: control }) => (
                                                <SelectField
                                                    label={t('branch')}
                                                    options={branchOptions.map(item => ({
                                                        id: item.id,
                                                        name: item.name,
                                                    }))}
                                                    value={control.value}
                                                    onChange={id => {
                                                        write.reset()
                                                        control.onChange(id)
                                                        if (!assignment.getFieldState('effectiveFrom').isDirty)
                                                            assignment.setValue(
                                                                'effectiveFrom',
                                                                todayAt(branchOptions.find(item => item.id === id)),
                                                                { shouldValidate: true }
                                                            )
                                                    }}
                                                    inputRef={control.ref}
                                                    error={!!feedback(assignment, 'branchId')}
                                                    helperText={feedback(assignment, 'branchId')}
                                                />
                                            )}
                                        />
                                        <Controller
                                            control={assignment.control}
                                            name="effectiveFrom"
                                            render={({ field: dateField }) => (
                                                <DateField
                                                    label={t('effectiveFrom')}
                                                    value={dateField.value}
                                                    onChange={next => {
                                                        if (
                                                            serverDateError ||
                                                            write.error === 'employees.assignment_overlap'
                                                        )
                                                            write.reset()
                                                        dateField.onChange(next)
                                                    }}
                                                    onBlur={dateField.onBlur}
                                                    inputRef={dateField.ref}
                                                    min={today}
                                                    error={!!dateError}
                                                    helperText={
                                                        dateError ??
                                                        t('beforeToday').replace('{date}', formatDate(today))
                                                    }
                                                />
                                            )}
                                        />
                                    </div>
                                    {unchanged && (
                                        <Typography color="text.secondary">{t('alreadyAssigned')}</Typography>
                                    )}
                                    {selectedId && effectiveFrom && !unchanged && retainsTransfer && (
                                        <Typography color="text.secondary">
                                            {t('futureTransfer').replace('{date}', formatDate(nextDate))}
                                        </Typography>
                                    )}
                                    <Button type="submit" variant="contained" disabled={write.pending || unchanged}>
                                        {t('applyBranch')}
                                    </Button>
                                </Stack>
                            )}
                        </section>
                    )}
                    {tab === 'compensation' && mayViewCompensation && (
                        <section className="employee-tab-panel">
                            <Typography component="h3" variant="subtitle1" fontWeight={700}>
                                {t('compensation')}
                            </Typography>
                            {compensation.state.status === 'loading' && <Typography>{t('loading')}</Typography>}
                            {compensation.state.status === 'failed' && (
                                <Toast
                                    event={compensation.state.error}
                                    severity="error"
                                    action={<Button onClick={compensation.retry}>{t('retry')}</Button>}
                                >
                                    {t('error')}
                                </Toast>
                            )}
                            {compensation.state.status === 'ready' && (
                                <Stack spacing={1} className="employee-history">
                                    {compensationItems.length === 0 && <Typography>{t('noCompensation')}</Typography>}
                                    {compensationItems.map(item => (
                                        <Paper variant="outlined" key={item.id} className="employee-history-row">
                                            <span>
                                                <strong>{item.payrollCode}</strong> ·{' '}
                                                {item.monthlyAmount ?? item.hourlyAmount} {item.currency}
                                            </span>
                                            <span>
                                                {item.effectiveFrom} → {item.effectiveTo ?? t('noEndDate')} ·{' '}
                                                {t('travelAllowance')}: {item.travelAllowance}{' '}
                                                {currencyLabel(item.currency)}
                                            </span>
                                        </Paper>
                                    ))}
                                </Stack>
                            )}
                            {mayEditCompensation && payroll.state.status === 'loading' && <AdminLoading />}
                            {mayEditCompensation && payroll.state.status === 'failed' && (
                                <AdminReadFailure {...props} error={payroll.state.error} retry={payroll.retry} />
                            )}
                            {mayEditCompensation && payroll.state.status === 'ready' && (
                                <Stack
                                    id={compensationId}
                                    component="form"
                                    spacing={2}
                                    className="employee-section"
                                    onSubmit={compensationForm.handleSubmit(value => {
                                        if (
                                            value.payrollCodeId !== activeCodeId ||
                                            !rates.some(rate => rate.id === value.revisionId)
                                        )
                                            return
                                        void write.run(
                                            () =>
                                                changeEmployeeCompensation(props.organizationId, employee, {
                                                    payrollCodeId: value.payrollCodeId,
                                                    revisionId: value.revisionId,
                                                    effectiveFrom: value.effectiveFrom,
                                                    travelAllowance: Number(value.travelAllowance),
                                                }),
                                            saveAndReload
                                        )
                                    })}
                                >
                                    {revisions.state.status === 'failed' && (
                                        <AdminReadFailure
                                            {...props}
                                            error={revisions.state.error}
                                            retry={revisions.retry}
                                        />
                                    )}
                                    <div className="employee-form-grid">
                                        <Controller
                                            control={compensationForm.control}
                                            name="payrollCodeId"
                                            render={({ field: control }) => (
                                                <SelectField
                                                    label={t('payrollCode')}
                                                    options={payroll.codes.map(item => ({
                                                        id: item.id,
                                                        name: item.code,
                                                    }))}
                                                    value={control.value}
                                                    onChange={id => {
                                                        compensationForm.setValue('revisionId', '')
                                                        control.onChange(id)
                                                    }}
                                                    inputRef={control.ref}
                                                />
                                            )}
                                        />
                                        <Controller
                                            control={compensationForm.control}
                                            name="revisionId"
                                            render={({ field: control }) => (
                                                <SelectField
                                                    label={t('revision')}
                                                    disabled={!rates.length}
                                                    options={rates.map(item => ({
                                                        id: item.id,
                                                        name: `${item.effectiveFrom} · ${item.monthlyAmount ?? item.hourlyAmount} ${item.currency}`,
                                                    }))}
                                                    value={control.value}
                                                    onChange={control.onChange}
                                                    inputRef={control.ref}
                                                />
                                            )}
                                        />
                                        {field(
                                            compensationForm,
                                            'effectiveFrom',
                                            t('effectiveFrom'),
                                            feedback(compensationForm, 'effectiveFrom'),
                                            'date'
                                        )}
                                        {field(
                                            compensationForm,
                                            'travelAllowance',
                                            t('travelAllowance'),
                                            feedback(compensationForm, 'travelAllowance'),
                                            'text',
                                            false,
                                            selectedRate?.currency
                                        )}
                                    </div>
                                    <Button type="submit" variant="contained" disabled={write.pending || !selectedRate}>
                                        {t('applyCompensation')}
                                    </Button>
                                </Stack>
                            )}
                        </section>
                    )}
                    {tab === 'account' && mayEdit && (
                        <section className="employee-tab-panel employee-account-actions">
                            <div>
                                <Stack spacing={0.5}>
                                    <Typography component="h3" variant="subtitle1" fontWeight={700}>
                                        {t('resendInvitation')}
                                    </Typography>
                                    <Typography variant="body2" color="text.secondary">
                                        {t('invitationHelp')}
                                    </Typography>
                                </Stack>
                                <Button
                                    variant="outlined"
                                    onClick={() =>
                                        void write.run(
                                            async () => {
                                                const response = await resendEmployeeInvitation(
                                                    props.organizationId,
                                                    employee.id
                                                )
                                                setInvitationToken(response.data.data.invitationToken)
                                            },
                                            () => undefined
                                        )
                                    }
                                >
                                    {t('resendInvitation')}
                                </Button>
                            </div>
                            <Stack
                                id={terminationId}
                                component="form"
                                direction="row"
                                spacing={2}
                                alignItems="end"
                                onSubmit={termination.handleSubmit(() => setTerminateOpen(true))}
                            >
                                {field(
                                    termination,
                                    'terminationDate',
                                    t('terminationDate'),
                                    feedback(termination, 'terminationDate'),
                                    'date'
                                )}
                                <Button type="submit" color="error" variant="contained">
                                    {t('terminate')}
                                </Button>
                            </Stack>
                        </section>
                    )}
                </Stack>
            </Modal>
            {confirmEarlier && (
                <ConfirmationDialog
                    open
                    title={t('confirmEarlier')}
                    description={t('earlierNotice')
                        .replace('{branch}', selectedBranch?.name ?? '')
                        .replace('{date}', formatDate(effectiveFrom))
                        .replace('{start}', startDate)}
                    confirmLabel={t('updateBoth')}
                    pending={write.pending}
                    onCancel={() => setConfirmEarlier(false)}
                    onConfirm={() => saveBranch(assignment.getValues(), true)}
                />
            )}
            <ConfirmationDialog
                open={terminateOpen}
                title={t('terminate')}
                description={t('terminationWarning')}
                pending={write.pending}
                confirmLabel={t('confirmTermination')}
                onCancel={() => setTerminateOpen(false)}
                onConfirm={() =>
                    void write.run(
                        () =>
                            terminateEmployee(props.organizationId, employee, termination.getValues('terminationDate')),
                        saveAndReload,
                        () => setTerminateOpen(false)
                    )
                }
            />
            {invitationToken && (
                <Modal
                    open
                    title={t('invitationResent')}
                    closeLabel={t('close')}
                    onClose={() => setInvitationToken(undefined)}
                    actions={<Button onClick={() => setInvitationToken(undefined)}>{t('close')}</Button>}
                >
                    <Stack spacing={2}>
                        <InvitationToken token={invitationToken} />
                    </Stack>
                </Modal>
            )}
        </>
    )
}

function field<T extends FieldValues>(
    form: UseFormReturn<T>,
    name: Path<T>,
    label: string,
    helperText?: string,
    type = 'text',
    disabled = false,
    currency?: string
) {
    if (type === 'date') {
        return (
            <Controller
                control={form.control}
                name={name}
                render={({ field: dateField }) => (
                    <DateField
                        label={label}
                        value={dateField.value ?? ''}
                        onChange={dateField.onChange}
                        onBlur={dateField.onBlur}
                        inputRef={dateField.ref}
                        disabled={disabled}
                        error={!!helperText}
                        helperText={helperText}
                    />
                )}
            />
        )
    }
    const { ref, ...input } = form.register(name)
    return (
        <InputField
            {...input}
            currency={currency}
            inputRef={ref}
            label={label}
            type={type}
            disabled={disabled}
            error={!!helperText}
            helperText={helperText}
        />
    )
}
