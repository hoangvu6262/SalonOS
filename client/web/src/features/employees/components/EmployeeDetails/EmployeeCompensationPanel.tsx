import { useCallback, useEffect } from 'react'
import { Button, Paper, Stack, Typography } from '@mui/material'
import { Controller, useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { changeEmployeeCompensation, readEmployeeCompensation, type Employee } from '@/api/employees'
import { readPayrollRates } from '@/api/payrollCodes'
import { SelectField } from '@/components/SelectField/SelectField'
import { Toast } from '@/components/Toast/Toast'
import { can, grants } from '@/features/access/utils/capabilities'
import { AdminLoading, AdminReadFailure } from '@/features/administration/components/AdminState/AdminState'
import type { AdminProps } from '@/features/administration/types/AdminProps'
import { employeeDate } from '@/features/employees/schemas/employeeForm'
import { useActivePayrollCodes } from '@/hooks/useActivePayrollCodes'
import type { useAdminWrite } from '@/hooks/useAdminWrite'
import { useEmployeeCopy } from '@/hooks/useEmployeeCopy'
import { useScopedRead } from '@/hooks/useScopedRead'
import { currencyLabel } from '@/utils/currency'
import { feedback, field } from './employeeFields'

const compensationSchema = z.object({
    payrollCodeId: z.string().min(1, 'required'),
    revisionId: z.string().min(1, 'required'),
    effectiveFrom: employeeDate,
    travelAllowance: z
        .string()
        .trim()
        .regex(/^\d+(\.\d{1,2})?$/, 'amountInvalid'),
})

type Props = AdminProps & {
    employee: Employee
    active: boolean
    write: ReturnType<typeof useAdminWrite>
    onSaved: () => void
}

export function EmployeeCompensationPanel({ employee, active, write, onSaved, ...props }: Props) {
    const { t } = useEmployeeCopy()
    const mayEditCompensation =
        can(props.organizationAccess, grants.employeeCompensationEdit) &&
        can(props.organizationAccess, grants.payrollCodes) &&
        !employee.terminationDate
    const loadCompensation = useCallback(
        (signal: AbortSignal) => readEmployeeCompensation(props.organizationId, employee.id, signal),
        [employee.id, props.organizationId]
    )
    const compensation = useScopedRead(JSON.stringify([props.organizationId, employee.id]), loadCompensation)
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
    const [payrollCodeId, revisionId] = useWatch({
        control: compensationForm.control,
        name: ['payrollCodeId', 'revisionId'],
    })
    const payroll = useActivePayrollCodes(props.organizationId, active && mayEditCompensation)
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

    // Keep the form mounted across tab changes so an unsaved allowance or effective date survives.
    if (!active) return null
    const compensationItems = compensation.state.status === 'ready' ? compensation.state.data : []
    return (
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
                                <strong>{item.payrollCode}</strong> · {item.monthlyAmount ?? item.hourlyAmount}{' '}
                                {item.currency}
                            </span>
                            <span>
                                {item.effectiveFrom} → {item.effectiveTo ?? t('noEndDate')} · {t('travelAllowance')}:{' '}
                                {item.travelAllowance} {currencyLabel(item.currency)}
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
                    component="form"
                    spacing={2}
                    className="employee-section"
                    onSubmit={compensationForm.handleSubmit(value => {
                        if (value.payrollCodeId !== activeCodeId || !rates.some(rate => rate.id === value.revisionId))
                            return
                        void write.run(
                            () =>
                                changeEmployeeCompensation(props.organizationId, employee, {
                                    payrollCodeId: value.payrollCodeId,
                                    revisionId: value.revisionId,
                                    effectiveFrom: value.effectiveFrom,
                                    travelAllowance: Number(value.travelAllowance),
                                }),
                            onSaved
                        )
                    })}
                >
                    {revisions.state.status === 'failed' && (
                        <AdminReadFailure {...props} error={revisions.state.error} retry={revisions.retry} />
                    )}
                    <div className="employee-form-grid">
                        <Controller
                            control={compensationForm.control}
                            name="payrollCodeId"
                            render={({ field: control }) => (
                                <SelectField
                                    label={t('payrollCode')}
                                    options={payroll.codes.map(item => ({ id: item.id, name: item.code }))}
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
                            feedback(t, compensationForm, 'effectiveFrom'),
                            'date'
                        )}
                        {field(
                            compensationForm,
                            'travelAllowance',
                            t('travelAllowance'),
                            feedback(t, compensationForm, 'travelAllowance'),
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
    )
}
