import { CurrencyField } from '@/components/CurrencyField/CurrencyField'
import { Toast } from '@/components/Toast/Toast'
import { useId } from 'react'
import { Button, Stack, Typography } from '@mui/material'
import { Controller, useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import {
    addPayrollRate,
    commissionModes,
    createPayrollCode,
    employmentTypes,
    updatePayrollCode,
    type PayrollCode,
} from '@/api/payrollCodes'
import { DateField } from '@/components/DateField/DateField'
import { InputField } from '@/components/InputField/InputField'
import { SelectField } from '@/components/SelectField/SelectField'
import { Modal } from '@/components/Modal/Modal'
import { LanguageSwitch } from '@/components/LanguageSwitch/LanguageSwitch'
import { useAdminWrite } from '@/hooks/useAdminWrite'
import { usePayrollCodeCopy } from '@/hooks/usePayrollCodeCopy'
import { payrollError, payrollCodeMessages, type PayrollCodeMessage } from '@/locales/payrollCodes'
import {
    payrollCodeSchema,
    toRateInput,
    type EditorMode,
    type PayrollCodeForm,
} from '@/features/payrollCodes/schemas/payrollCodeForm'
import type { AdminProps } from '@/features/administration/types/AdminProps'

type Props = AdminProps & {
    mode: EditorMode
    code?: PayrollCode
    reloading: boolean
    onClose: () => void
    reload: () => void
}

export function PayrollCodeEditor({ mode, code, reloading, onClose, reload, ...props }: Props) {
    const { t } = usePayrollCodeCopy()
    const write = useAdminWrite(props)
    const formId = useId()
    const latest = code?.latestRate
    const form = useForm<PayrollCodeForm>({
        resolver: zodResolver(payrollCodeSchema(mode, mode === 'revision' ? latest?.effectiveFrom : undefined)),
        defaultValues: {
            code: code?.code ?? '',
            description: code?.description ?? '',
            employmentType: code?.employmentType ?? employmentTypes.fullTime,
            effectiveFrom: '',
            currency: latest?.currency ?? '',
            monthlyAmount: latest?.monthlyAmount ?? '',
            hourlyAmount: latest?.hourlyAmount ?? '',
            overtimeAmountPerHour: latest?.overtimeAmountPerHour ?? '',
            commissionMode: latest?.commissionMode ?? commissionModes.none,
            commissionValue: latest?.commissionValue ?? '',
        },
    })
    const [employmentType, commissionMode, currency] = useWatch({
        control: form.control,
        name: ['employmentType', 'commissionMode', 'currency'],
    })
    const title = t(mode === 'create' ? 'create' : mode === 'description' ? 'edit' : 'revision')
    const blocked = reloading || write.pending || write.reloadRequired || (mode !== 'create' && !code?.isActive)
    function feedback(name: keyof PayrollCodeForm) {
        const local = form.formState.errors[name]?.message
        const server = write.fieldErrors?.[name]?.[0]
        if (local && Object.hasOwn(payrollCodeMessages, local)) return t(local as PayrollCodeMessage)
        return server ? t(payrollError(server, 'invalid')) : undefined
    }
    function input(name: keyof PayrollCodeForm, label: PayrollCodeMessage, type = 'text') {
        const { ref, ...field } = form.register(name)
        const message = feedback(name)
        const decimal = ['monthlyAmount', 'hourlyAmount', 'overtimeAmountPerHour', 'commissionValue'].includes(name)
        const monetary = decimal && (name !== 'commissionValue' || commissionMode === commissionModes.fixed)
        return (
            <InputField
                {...field}
                inputRef={ref}
                type={type}
                label={t(label)}
                error={!!message}
                helperText={message}
                currency={monetary ? currency : undefined}
                slotProps={decimal ? { htmlInput: { inputMode: 'decimal' } } : undefined}
            />
        )
    }
    const submit = form.handleSubmit(value => {
        if (blocked) return
        const onSaved = () => {
            onClose()
            reload()
        }
        if (mode === 'create') {
            return write.run(
                () =>
                    createPayrollCode(props.organizationId, {
                        code: value.code,
                        description: value.description,
                        employmentType: value.employmentType,
                        rate: toRateInput(value),
                    }),
                onSaved
            )
        }
        if (!code) return
        return write.run(
            () =>
                mode === 'description'
                    ? updatePayrollCode(props.organizationId, code, value.description)
                    : addPayrollRate(props.organizationId, code, toRateInput(value)),
            onSaved
        )
    })

    return (
        <Modal
            open
            size="wide"
            title={title}
            closeLabel={t('close')}
            onClose={onClose}
            busy={write.pending}
            headerActions={<LanguageSwitch />}
            actions={
                <>
                    <Button onClick={onClose} disabled={write.pending}>
                        {t('cancel')}
                    </Button>
                    <Button type="submit" form={formId} variant="contained" disableElevation disabled={blocked}>
                        {t('save')}
                    </Button>
                </>
            }
        >
            <Stack id={formId} component="form" onSubmit={submit} noValidate spacing={2}>
                {code && (
                    <Typography variant="subtitle1" fontWeight={650}>
                        {code.code} · {t(code.employmentType === employmentTypes.fullTime ? 'fullTime' : 'partTime')}
                    </Typography>
                )}
                {mode === 'create' && (
                    <>
                        <div className="payroll-code-fields">
                            {input('code', 'code')}
                            <Controller
                                control={form.control}
                                name="employmentType"
                                render={({ field }) => (
                                    <SelectField
                                        label={t('employmentType')}
                                        options={[
                                            { id: employmentTypes.fullTime, name: t('fullTime') },
                                            { id: employmentTypes.partTime, name: t('partTime') },
                                        ]}
                                        value={field.value}
                                        name={field.name}
                                        inputRef={field.ref}
                                        onBlur={field.onBlur}
                                        onChange={field.onChange}
                                    />
                                )}
                            />
                        </div>
                    </>
                )}
                {mode !== 'revision' && input('description', 'description')}
                {mode !== 'description' && (
                    <>
                        {mode === 'revision' && latest && (
                            <Typography color="text.secondary" variant="body2">
                                {t('existingRate')} · {latest.effectiveFrom}. {t('remarks')}
                            </Typography>
                        )}
                        <div className="payroll-code-fields">
                            <Controller
                                control={form.control}
                                name="effectiveFrom"
                                render={({ field }) => (
                                    <DateField
                                        label={t('effectiveFrom')}
                                        value={field.value}
                                        onChange={field.onChange}
                                        onBlur={field.onBlur}
                                        inputRef={field.ref}
                                        error={!!feedback('effectiveFrom')}
                                        helperText={feedback('effectiveFrom')}
                                    />
                                )}
                            />
                            <Controller
                                control={form.control}
                                name="currency"
                                render={({ field }) => (
                                    <CurrencyField
                                        value={field.value}
                                        inputRef={field.ref}
                                        onChange={field.onChange}
                                        onBlur={field.onBlur}
                                        label={t('currency')}
                                        helperText={feedback('currency')}
                                        disabled={!!blocked}
                                    />
                                )}
                            />
                            {employmentType === employmentTypes.fullTime
                                ? input('monthlyAmount', 'monthlyAmount')
                                : input('hourlyAmount', 'hourlyAmount')}
                        </div>
                        <Typography component="h3" variant="subtitle2">
                            {t('additionalTerms')}
                        </Typography>
                        <div className="payroll-code-fields">
                            {input('overtimeAmountPerHour', 'overtimeAmountPerHour')}
                            <Controller
                                control={form.control}
                                name="commissionMode"
                                render={({ field }) => (
                                    <SelectField
                                        label={t('commissionMode')}
                                        options={[
                                            { id: commissionModes.none, name: t('none') },
                                            { id: commissionModes.fixed, name: t('fixed') },
                                            { id: commissionModes.percent, name: t('percent') },
                                        ]}
                                        value={field.value}
                                        name={field.name}
                                        inputRef={field.ref}
                                        onBlur={field.onBlur}
                                        onChange={field.onChange}
                                        error={!!feedback('commissionMode')}
                                        helperText={feedback('commissionMode')}
                                    />
                                )}
                            />
                            {commissionMode !== commissionModes.none &&
                                input(
                                    'commissionValue',
                                    commissionMode === commissionModes.percent ? 'commissionPercent' : 'commissionValue'
                                )}
                        </div>
                    </>
                )}
                {write.error && !Object.keys(write.fieldErrors ?? {}).some(name => name in form.getValues()) && (
                    <Toast
                        severity="error"
                        action={
                            write.reloadRequired && (
                                <Button
                                    onClick={() => {
                                        reload()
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
            </Stack>
        </Modal>
    )
}
