import { useCallback, useEffect, useId, useState } from 'react'
import { Alert, Button, Paper, Stack, Tab, Tabs, Typography } from '@mui/material'
import ContentCopyRounded from '@mui/icons-material/ContentCopyRounded'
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
import { readPayrollRates, type PayrollCode, type Rate } from '@/api/payrollCodes'
import { InputField } from '@/components/InputField/InputField'
import { Modal } from '@/components/Modal/Modal'
import { SelectField } from '@/components/SelectField/SelectField'
import { ConfirmationDialog } from '@/features/administration/components/ConfirmationDialog/ConfirmationDialog'
import type { AdminProps } from '@/features/administration/types/AdminProps'
import { can, grants } from '@/features/access/utils/capabilities'
import { useAdminWrite } from '@/hooks/useAdminWrite'
import { useEmployeeCopy } from '@/hooks/useEmployeeCopy'
import { useScopedRead } from '@/hooks/useScopedRead'

const profileSchema = z.object({
    fullName: z.string().trim().min(1, 'required').max(160, 'tooLong'),
    phone: z.string().trim().min(1, 'required').max(40, 'tooLong'),
})
const branchSchema = z.object({ branchId: z.string().min(1, 'required'), effectiveFrom: z.string().min(1, 'required') })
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

type Props = AdminProps & {
    employee: Employee
    branchOptions: Branch[]
    payrollCodes: PayrollCode[]
    onClose: () => void
    reload: () => void
}

type EmployeeTab = 'profile' | 'branches' | 'compensation' | 'account'

export function EmployeeDetails({ employee, branchOptions, payrollCodes, onClose, reload, ...props }: Props) {
    const { t } = useEmployeeCopy()
    const write = useAdminWrite(props)
    const mayEdit = can(props.organizationAccess, grants.employeeEdit) && !employee.terminationDate
    const mayViewCompensation =
        can(props.organizationAccess, grants.employeeCompensationView) &&
        props.organizationAccess.enabledFeatures.includes('payroll')
    const mayEditCompensation =
        can(props.organizationAccess, grants.employeeCompensationEdit) &&
        props.organizationAccess.enabledFeatures.includes('payroll') &&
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
    const assignment = useForm({
        resolver: zodResolver(branchSchema),
        defaultValues: { branchId: '', effectiveFrom: '' },
    })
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
    const payrollCodeId = useWatch({ control: compensationForm.control, name: 'payrollCodeId' })
    const [rates, setRates] = useState<Rate[]>([])
    const [tab, setTab] = useState<EmployeeTab>('profile')
    const [terminateOpen, setTerminateOpen] = useState(false)
    const [invitationToken, setInvitationToken] = useState<string>()
    const [copied, setCopied] = useState(false)
    useEffect(() => {
        if (!payrollCodeId) return
        const controller = new AbortController()
        void readPayrollRates(props.organizationId, payrollCodeId, controller.signal)
            .then(items => {
                setRates(items)
                const selected = compensationForm.getValues('revisionId')
                if (!items.some(item => item.id === selected))
                    compensationForm.setValue('revisionId', items[0]?.id ?? '')
            })
            .catch(() => undefined)
        return () => controller.abort()
    }, [compensationForm, payrollCodeId, props.organizationId])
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
                            {employee.email} · {employee.startDate}
                        </Typography>
                    </div>
                    {write.error && <Alert severity="error">{t('saveFailed')}</Alert>}
                    <Tabs
                        value={tab}
                        onChange={(_, value: EmployeeTab) => setTab(value)}
                        variant="scrollable"
                        scrollButtons="auto"
                        className="employee-details-tabs"
                        aria-label={t('manage')}
                    >
                        <Tab value="profile" label={t('profile')} />
                        <Tab value="branches" label={t('branches')} />
                        {mayViewCompensation && <Tab value="compensation" label={t('compensation')} />}
                        {mayEdit && <Tab value="account" label={t('account')} />}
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
                                    <Button type="submit" variant="contained" disabled={write.pending}>
                                        {t('updateProfile')}
                                    </Button>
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
                                            {item.effectiveFrom} → {item.effectiveTo ?? t('noEndDate')}
                                        </span>
                                    </Paper>
                                ))}
                            </Stack>
                            {mayEdit && (
                                <Stack
                                    id={branchId}
                                    component="form"
                                    spacing={2}
                                    className="employee-section"
                                    onSubmit={assignment.handleSubmit(
                                        value =>
                                            void write.run(
                                                () =>
                                                    changeEmployeeBranches(props.organizationId, employee, {
                                                        effectiveFrom: value.effectiveFrom,
                                                        branchIds: [value.branchId],
                                                    }),
                                                saveAndReload
                                            )
                                    )}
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
                                                    onChange={control.onChange}
                                                    inputRef={control.ref}
                                                    error={!!feedback(assignment, 'branchId')}
                                                    helperText={feedback(assignment, 'branchId')}
                                                />
                                            )}
                                        />
                                        {field(
                                            assignment,
                                            'effectiveFrom',
                                            t('effectiveFrom'),
                                            feedback(assignment, 'effectiveFrom'),
                                            'date'
                                        )}
                                    </div>
                                    <Button type="submit" variant="contained" disabled={write.pending}>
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
                            {compensation.state.status === 'failed' && <Alert severity="error">{t('error')}</Alert>}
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
                                                {t('travelAllowance')}: {item.travelAllowance}
                                            </span>
                                        </Paper>
                                    ))}
                                </Stack>
                            )}
                            {mayEditCompensation && (
                                <Stack
                                    id={compensationId}
                                    component="form"
                                    spacing={2}
                                    className="employee-section"
                                    onSubmit={compensationForm.handleSubmit(
                                        value =>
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
                                    )}
                                >
                                    <div className="employee-form-grid">
                                        <Controller
                                            control={compensationForm.control}
                                            name="payrollCodeId"
                                            render={({ field: control }) => (
                                                <SelectField
                                                    label={t('payrollCode')}
                                                    options={payrollCodes.map(item => ({
                                                        id: item.id,
                                                        name: item.code,
                                                    }))}
                                                    value={control.value}
                                                    onChange={control.onChange}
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
                                            feedback(compensationForm, 'travelAllowance')
                                        )}
                                    </div>
                                    <Button type="submit" variant="contained" disabled={write.pending}>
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
                        <Alert severity="warning">{t('invitationHelp')}</Alert>
                        <Paper variant="outlined" className="employee-invitation-token">
                            {invitationToken}
                        </Paper>
                        <Button
                            startIcon={<ContentCopyRounded />}
                            onClick={() => {
                                void navigator.clipboard.writeText(invitationToken)
                                setCopied(true)
                            }}
                        >
                            {t(copied ? 'copied' : 'copy')}
                        </Button>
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
    disabled = false
) {
    const { ref, ...input } = form.register(name)
    return (
        <InputField
            {...input}
            inputRef={ref}
            label={label}
            type={type}
            disabled={disabled}
            error={!!helperText}
            helperText={helperText}
        />
    )
}
