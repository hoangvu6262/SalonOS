import { useEffect, useRef, useState } from 'react'
import { Alert, Button, Divider, IconButton, Stack, Typography } from '@mui/material'
import RemoveCircleOutline from '@mui/icons-material/RemoveCircleOutline'
import { Controller, useFieldArray, useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import type { AppointmentView, AppointmentsApi, WorkResult } from '@/api/appointments'
import { isTransientRequestError } from '@/api/client'
import { InputField } from '@/components/InputField/InputField'
import { SelectField } from '@/components/SelectField/SelectField'
import { AppointmentReadStatus } from '@/features/appointments/components/AppointmentReadStatus/AppointmentReadStatus'
import { WorkHistory, WorkSummary } from '@/features/appointments/components/WorkHistory/WorkHistory'
import { workSchema, showUnits, units, type WorkDraft } from '@/features/appointments/schemas/completedWork'
import { appointmentErrorMessage, extractErrorCode } from '@/features/appointments/utils/errorMessage'
import { useBookingCatalog } from '@/hooks/useAppointmentWork'
import { useLanguage } from '@/hooks/useLanguage'
import { workMessages } from '@/locales/completedWork'
import { amountPattern } from '@/utils/amount'
import { currencyCodes, currencyLabel } from '@/utils/currency'

type Props = {
    appointment: AppointmentView
    api: AppointmentsApi
    work: WorkResult
    onBusy: (busy: boolean) => void
    onSaved: () => void
    onReload: () => void
}

const currencies = currencyCodes.map(id => ({ id, name: currencyLabel(id) }))
const emptyLine = () => ({ methodId: '', amount: '' })

export function CompletedWorkForm({ appointment, api, work, onBusy, onSaved, onReload }: Props) {
    const { language } = useLanguage()
    const copy = workMessages[language]
    const current = work.revisions[0]
    const [editing, setEditing] = useState(!current)
    const [error, setError] = useState<unknown>(null)
    const { organizationId, branchId } = appointment
    const sources = useBookingCatalog(organizationId, branchId, 'customerSources', editing)
    const methods = useBookingCatalog(organizationId, branchId, 'paymentMethods', editing)
    const form = useForm<WorkDraft>({
        resolver: zodResolver(
            workSchema.refine(
                draft =>
                    draft.bookingSourceId === current?.source.id ||
                    (sources.state.status === 'ready' && sources.state.data.some(s => s.id === draft.bookingSourceId)),
                { path: ['bookingSourceId'], message: 'inactive' }
            )
        ),
        defaultValues: {
            bookingSourceId: current?.source.id ?? appointment.bookingSourceId ?? '',
            currency: current?.currency ?? '',
            points: current?.points ?? '0',
            discount: current?.discount ?? '0',
            notes: current?.notes ?? '',
            payments: current?.payments.map(({ methodId, amount }) => ({ methodId, amount })) ?? [emptyLine()],
        },
    })
    const {
        control,
        formState: { errors, isSubmitting },
    } = form
    const { fields, append, remove } = useFieldArray({ control, name: 'payments' })
    const payments = useWatch({ control, name: 'payments' })
    const points = useWatch({ control, name: 'points' }).trim()
    const currency = useWatch({ control, name: 'currency' })
    const amounts = payments.map(p => p.amount.trim())
    const paid = amounts.every(v => amountPattern.test(v)) ? amounts.reduce((sum, v) => sum + units(v), 0n) : null
    const gross = paid !== null && amountPattern.test(points) ? paid + units(points) : null
    const pending = useRef<{ identity: string; requestId: string } | null>(null)
    const active = useRef(true)
    useEffect(() => {
        active.current = true
        return () => {
            active.current = false
        }
    }, [])
    const stale = ['work.conflict', 'appointments.stale_version'].includes(extractErrorCode(error) ?? '')
    const save = async (draft: WorkDraft) => {
        if (isSubmitting || stale) return
        const intent = { ...draft, expectedVersion: appointment.version, expectedRevision: current?.revision ?? null }
        const identity = JSON.stringify(intent)
        if (pending.current?.identity !== identity) pending.current = { identity, requestId: crypto.randomUUID() }
        onBusy(true)
        setError(null)
        try {
            await api.saveWork(appointment.id, { ...intent, requestId: pending.current.requestId })
            if (active.current) onSaved()
        } catch (reason) {
            if (active.current) setError(reason)
        } finally {
            if (active.current) onBusy(false)
        }
    }
    if (current && !editing)
        return (
            <Stack spacing={2}>
                <WorkSummary row={current} appointment={appointment} />
                {work.canManage && (
                    <>
                        <Button variant="outlined" onClick={() => setEditing(true)}>
                            {copy.edit}
                        </Button>
                        {current.revision > 1 && <WorkHistory appointment={appointment} api={api} />}
                    </>
                )}
            </Stack>
        )
    if (sources.state.status !== 'ready' || methods.state.status !== 'ready')
        return (
            <Stack>
                <AppointmentReadStatus read={sources} label={copy.source} failure={copy.unavailable} />
                <AppointmentReadStatus read={methods} label={copy.method} failure={copy.unavailable} />
            </Stack>
        )
    const sourceOptions = current
        ? [current.source, ...sources.state.data.filter(s => s.id !== current.source.id)]
        : sources.state.data
    const methodOptions = new Map(methods.state.data.map(m => [m.id, m.name]))
    current?.payments.forEach(line => methodOptions.set(line.methodId, line.methodName))
    const options = Array.from(methodOptions, ([id, name]) => ({ id, name }))
    const sourceMissing =
        !!appointment.bookingSourceId && !sourceOptions.some(s => s.id === appointment.bookingSourceId)
    return (
        <form onSubmit={event => void form.handleSubmit(save)(event)} noValidate className="appointment-editor__form">
            <div className="appointment-editor__grid">
                <Controller
                    control={control}
                    name="bookingSourceId"
                    render={({ field: { ref, ...field } }) => (
                        <SelectField
                            {...field}
                            inputRef={ref}
                            label={copy.source}
                            options={sourceOptions}
                            placeholder={copy.choose}
                            disabled={isSubmitting}
                            error={
                                !!errors.bookingSourceId ||
                                (sourceMissing && field.value === appointment.bookingSourceId)
                            }
                            helperText={
                                errors.bookingSourceId
                                    ? errors.bookingSourceId.message === 'inactive'
                                        ? copy.inactive
                                        : copy.required
                                    : sourceMissing && field.value === appointment.bookingSourceId
                                      ? copy.inactive
                                      : undefined
                            }
                        />
                    )}
                />
                <Controller
                    control={control}
                    name="currency"
                    render={({ field: { ref, ...field } }) => (
                        <SelectField
                            {...field}
                            inputRef={ref}
                            label={copy.currency}
                            options={currencies}
                            placeholder={copy.choose}
                            disabled={!!current || isSubmitting}
                            error={!!errors.currency}
                            helperText={errors.currency && copy.required}
                        />
                    )}
                />
            </div>
            {!sourceOptions.length && <Alert severity="warning">{copy.noSources}</Alert>}
            {!options.length && <Alert severity="info">{copy.noMethods}</Alert>}
            {fields.map((row, index) => (
                <Stack key={row.id} direction="row" alignItems="center">
                    <div className="appointment-editor__grid appointment-editor__payment">
                        <Controller
                            control={control}
                            name={`payments.${index}.methodId`}
                            render={({ field: { ref, ...field }, fieldState }) => (
                                <SelectField
                                    {...field}
                                    inputRef={ref}
                                    options={options}
                                    label={copy.method}
                                    placeholder={copy.choose}
                                    disabled={isSubmitting}
                                    error={!!fieldState.error}
                                    helperText={fieldState.error && copy.required}
                                />
                            )}
                        />
                        <Controller
                            control={control}
                            name={`payments.${index}.amount`}
                            render={({ field: { ref, ...field }, fieldState }) => (
                                <InputField
                                    {...field}
                                    inputRef={ref}
                                    label={copy.amount}
                                    currency={currency}
                                    disabled={isSubmitting}
                                    error={!!fieldState.error}
                                    helperText={
                                        fieldState.error &&
                                        (fieldState.error.message === 'positiveAmount' ? copy.positive : copy.invalid)
                                    }
                                />
                            )}
                        />
                    </div>
                    <IconButton aria-label={copy.remove} disabled={isSubmitting} onClick={() => remove(index)}>
                        <RemoveCircleOutline />
                    </IconButton>
                </Stack>
            ))}
            <Button disabled={!options.length || isSubmitting} onClick={() => append(emptyLine())}>
                {copy.add}
            </Button>
            <Divider />
            <div className="appointment-editor__grid">
                {(['points', 'discount'] as const).map(name => (
                    <Controller
                        key={name}
                        control={control}
                        name={name}
                        render={({ field: { ref, ...field }, fieldState }) => (
                            <InputField
                                {...field}
                                inputRef={ref}
                                label={copy[name]}
                                disabled={isSubmitting}
                                error={!!fieldState.error}
                                helperText={
                                    fieldState.error &&
                                    (fieldState.error.message === 'positiveTotal' ? copy.positiveTotal : copy.invalid)
                                }
                            />
                        )}
                    />
                ))}
            </div>
            <Controller
                control={control}
                name="notes"
                render={({ field: { ref, ...field } }) => (
                    <InputField
                        {...field}
                        inputRef={ref}
                        label={copy.notes}
                        disabled={isSubmitting}
                        multiline
                        minRows={2}
                    />
                )}
            />
            <Stack spacing={1}>
                <Typography>
                    {copy.paid} · {paid === null ? '—' : showUnits(paid)} {currency}
                </Typography>
                <Typography variant="subtitle1">
                    {copy.gross} · <output aria-label={copy.gross}>{gross === null ? '—' : showUnits(gross)}</output>{' '}
                    {currency}
                </Typography>
            </Stack>
            {!!error && <Alert severity="error">{appointmentErrorMessage(error, language)}</Alert>}
            {stale ? (
                <Button onClick={onReload}>{copy.reload}</Button>
            ) : (
                <Button type="submit" variant="contained" disabled={isSubmitting || !sourceOptions.length}>
                    {error && isTransientRequestError(error) ? copy.retry : current ? copy.save : copy.submit}
                </Button>
            )}
        </form>
    )
}
