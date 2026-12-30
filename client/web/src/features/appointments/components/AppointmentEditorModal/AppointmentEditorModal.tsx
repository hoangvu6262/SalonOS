import HistoryRounded from '@mui/icons-material/HistoryRounded'
import EventBusyOutlined from '@mui/icons-material/EventBusyOutlined'
import PersonAddAltRounded from '@mui/icons-material/PersonAddAltRounded'
import EventRepeatOutlined from '@mui/icons-material/EventRepeatOutlined'
import InfoOutlined from '@mui/icons-material/InfoOutlined'
import { useEffect, useMemo, useState } from 'react'
import { Controller, useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import {
    Alert,
    Button,
    Checkbox,
    Chip,
    CircularProgress,
    FormControlLabel,
    Radio,
    RadioGroup,
    Stack,
    Tab,
    Tabs,
    ToggleButton,
    ToggleButtonGroup,
    Typography,
} from '@mui/material'
import type {
    AppointmentsApi,
    AppointmentStatus,
    AppointmentView,
    CheckAppointmentResult,
    UnavailableReason,
} from '@/api/appointments'
import { customerApi, type Customer } from '@/api/customers'
import type { ServiceRow } from '@/api/services'
import { DateField } from '@/components/DateField/DateField'
import { InputField } from '@/components/InputField/InputField'
import { Modal } from '@/components/Modal/Modal'
import { SelectField } from '@/components/SelectField/SelectField'
import { TimeField } from '@/components/TimeField/TimeField'
import { Toast } from '@/components/Toast/Toast'
import {
    assignAppointmentSchema,
    cancelAppointmentSchema,
    createAppointmentSchema,
    rescheduleAppointmentSchema,
    type AssignAppointmentFormValues,
    type CancelAppointmentFormValues,
    type CreateAppointmentFormValues,
    type RescheduleAppointmentFormValues,
} from '@/features/appointments/schemas/appointment'
import { appointmentErrorMessage, extractErrorCode, validationText } from '@/features/appointments/utils/errorMessage'
import { useLanguage } from '@/hooks/useLanguage'
import { appointmentMessages } from '@/locales/appointments'
import { branchDate, formatBranchInstant, formatLocalRange, splitLocalDateTime } from '@/utils/branchDate'
import './AppointmentEditorModal.scss'

export type EditorSection = 'details' | 'reschedule' | 'assign' | 'cancel' | 'history'

export type EditorTarget =
    | { mode: 'create'; initialDate?: string; initialStartTime?: string; initialEndTime?: string }
    | { mode: 'view'; appointmentId: string; initialSection?: EditorSection }

type Capabilities = {
    canCreate: boolean
    canEdit: boolean
    canAssign: boolean
    canConfirm: boolean
    canCancel: boolean
    canViewCustomers: boolean
    canAddCustomer: boolean
}

type Props = {
    open: boolean
    target: EditorTarget | null
    organizationId: string
    branchId: string
    branchTimeZone: string
    api: AppointmentsApi
    services: readonly ServiceRow[]
    capabilities: Capabilities
    onClose: () => void
    onMutated: (feedbackMessage: string) => void
}

function statusChipColor(status: AppointmentStatus): 'default' | 'warning' | 'info' | 'success' | 'error' {
    switch (status) {
        case 'pending_assignment':
            return 'warning'
        case 'pending_confirmation':
            return 'info'
        case 'confirmed':
            return 'success'
        case 'cancelled':
            return 'default'
    }
}

function reasonLabel(reason: string, copy: (typeof appointmentMessages)['en']) {
    if (Object.hasOwn(copy.reasons, reason)) {
        return copy.reasons[reason as UnavailableReason]
    }
    return copy.reasons.fallback
}

function AvailabilityDiagnostics({
    loading,
    result,
    error,
    selectedEmployeeId,
    onSelectEmployee,
    allowUnassigned,
    requireExplicitSingle,
}: {
    loading: boolean
    result: CheckAppointmentResult | null
    error: string | null
    selectedEmployeeId: string
    onSelectEmployee: (id: string) => void
    allowUnassigned: boolean
    requireExplicitSingle?: boolean
}) {
    const { language } = useLanguage()
    const copy = appointmentMessages[language]

    if (loading && !result) {
        return (
            <div className="appointment-editor__availability">
                <Stack direction="row" spacing={1} alignItems="center" className="appointment-editor__check-status">
                    <CircularProgress size={16} />
                    <Typography variant="body2" color="text.secondary">
                        {copy.editor.checkingAvailability}
                    </Typography>
                </Stack>
            </div>
        )
    }

    if (error && !result) {
        return (
            <Alert severity="warning" variant="outlined">
                {error}
            </Alert>
        )
    }

    if (!result) return null

    const durationMins = Math.round(
        (Date.parse(result.window.serviceEndUtc) - Date.parse(result.window.startUtc)) / 60000
    )
    const cleanupMins = Math.round(
        (Date.parse(result.window.cleanupEndUtc) - Date.parse(result.window.serviceEndUtc)) / 60000
    )
    const unavailable = result.unavailableEmployees ?? []

    return (
        <div
            className={
                loading
                    ? 'appointment-editor__availability appointment-editor__availability--refreshing'
                    : 'appointment-editor__availability'
            }
        >
            <Stack direction="row" justifyContent="space-between" alignItems="center" spacing={1}>
                <Typography variant="caption" color="text.secondary" className="appointment-editor__duration">
                    {copy.editor.durationSummary(durationMins, cleanupMins)}
                </Typography>
                {loading && <CircularProgress size={14} />}
            </Stack>

            {error && (
                <Alert severity="warning" variant="outlined">
                    {error}
                </Alert>
            )}

            {requireExplicitSingle && result.eligibleEmployees.length === 1 && !selectedEmployeeId && (
                <Alert severity="info" variant="outlined" className="appointment-editor__single-hint">
                    {copy.editor.singleEligibleHint}
                </Alert>
            )}

            <Typography variant="subtitle2" className="appointment-editor__group-title">
                {copy.editor.eligibleHeading}
            </Typography>

            <RadioGroup value={selectedEmployeeId} onChange={event => onSelectEmployee(event.target.value)}>
                {allowUnassigned && (
                    <FormControlLabel
                        value=""
                        control={<Radio size="small" />}
                        disabled={!result.hasUnassignedPlace}
                        label={
                            <span className="appointment-editor__option-label">
                                {copy.editor.leaveUnassigned}
                                {!result.hasUnassignedPlace && (
                                    <Typography component="span" variant="caption" color="error">
                                        {' '}
                                        — {copy.editor.noUnassignedPlace}
                                    </Typography>
                                )}
                            </span>
                        }
                    />
                )}
                {result.eligibleEmployees.length === 0 ? (
                    <Typography variant="body2" color="text.secondary" className="appointment-editor__empty-note">
                        {copy.editor.noEligibleEmployees}
                    </Typography>
                ) : (
                    result.eligibleEmployees.map(emp => (
                        <FormControlLabel
                            key={emp.id}
                            value={emp.id}
                            control={<Radio size="small" />}
                            label={`${emp.fullName} (${emp.code})`}
                        />
                    ))
                )}
            </RadioGroup>

            {unavailable.length > 0 && (
                <div className="appointment-editor__unavailable">
                    <Typography variant="subtitle2" className="appointment-editor__group-title">
                        {copy.editor.unavailableHeading}
                    </Typography>
                    <ul className="appointment-editor__unavailable-list">
                        {unavailable.map(emp => (
                            <li key={emp.id} className="appointment-editor__unavailable-item">
                                <span className="appointment-editor__unavailable-name">
                                    {emp.fullName} ({emp.code})
                                </span>
                                <Chip size="small" variant="outlined" label={reasonLabel(emp.reason, copy)} />
                            </li>
                        ))}
                    </ul>
                </div>
            )}
        </div>
    )
}

function CreateAppointmentContent({
    organizationId,
    branchId,
    branchTimeZone,
    api,
    services,
    capabilities,
    initialDate,
    initialStartTime,
    initialEndTime,
    onClose,
    onMutated,
}: {
    organizationId: string
    branchId: string
    branchTimeZone: string
    api: AppointmentsApi
    services: readonly ServiceRow[]
    capabilities: Capabilities
    initialDate?: string
    initialStartTime?: string
    initialEndTime?: string
    onClose: () => void
    onMutated: (message: string) => void
}) {
    const { language } = useLanguage()
    const copy = appointmentMessages[language]
    const defaultDate = initialDate || branchDate(branchTimeZone)
    const [requestId, setRequestId] = useState(() => crypto.randomUUID())

    const [customers, setCustomers] = useState<Customer[]>([])
    const [checkState, setCheckState] = useState<{
        key: string
        status: 'ready' | 'error'
        result: CheckAppointmentResult | null
        error: string | null
    } | null>(null)
    const [submitError, setSubmitError] = useState<unknown>(null)
    const [busy, setBusy] = useState(false)

    const {
        control,
        handleSubmit,
        setValue,
        formState: { errors },
    } = useForm<CreateAppointmentFormValues>({
        resolver: zodResolver(createAppointmentSchema),
        defaultValues: {
            customerMode: capabilities.canViewCustomers ? 'existing' : 'new',
            customerId: '',
            customerFullName: '',
            customerPhone: '',
            customerEmail: '',
            serviceIds: services.length === 1 ? [services[0].id] : [],
            date: defaultDate,
            startTime: initialStartTime || '10:00',
            endTime: initialEndTime || '',
            employeeId: '',
            confirm: false,
            notes: '',
        },
    })

    const customerMode = useWatch({ control, name: 'customerMode' })
    const watchedServices = useWatch({ control, name: 'serviceIds' })
    const watchedDate = useWatch({ control, name: 'date' })
    const watchedStart = useWatch({ control, name: 'startTime' })
    const watchedEnd = useWatch({ control, name: 'endTime' })
    const watchedEmployee = useWatch({ control, name: 'employeeId' })

    useEffect(() => {
        if (!capabilities.canViewCustomers) return
        const controller = new AbortController()
        void customerApi(organizationId, branchId)
            .list('', controller.signal)
            .then(data => {
                if (!controller.signal.aborted) setCustomers(data)
            })
            .catch(() => {})
        return () => controller.abort()
    }, [organizationId, branchId, capabilities.canViewCustomers])

    const canRunCheck =
        !!watchedDate &&
        /^([01]\d|2[0-3]):[0-5]\d$/.test(watchedStart) &&
        watchedServices.length > 0 &&
        (!watchedEnd || (/^([01]\d|2[0-3]):[0-5]\d$/.test(watchedEnd) && watchedEnd > watchedStart))
    const checkKey = canRunCheck
        ? JSON.stringify([watchedDate, watchedStart, watchedEnd, watchedServices, language])
        : ''

    useEffect(() => {
        if (!canRunCheck) return
        const controller = new AbortController()
        const timer = window.setTimeout(() => {
            void api
                .check(
                    {
                        localStart: `${watchedDate}T${watchedStart}:00`,
                        localEnd: watchedEnd ? `${watchedDate}T${watchedEnd}:00` : null,
                        serviceIds: watchedServices,
                    },
                    controller.signal
                )
                .then(res => {
                    if (!controller.signal.aborted) {
                        setCheckState({ key: checkKey, status: 'ready', result: res, error: null })
                    }
                })
                .catch(err => {
                    if (!controller.signal.aborted) {
                        setCheckState({
                            key: checkKey,
                            status: 'error',
                            result: null,
                            error: appointmentErrorMessage(err, language),
                        })
                    }
                })
        }, 180)

        return () => {
            window.clearTimeout(timer)
            controller.abort()
        }
    }, [api, canRunCheck, checkKey, watchedDate, watchedStart, watchedEnd, watchedServices, language])

    const checkLoading = canRunCheck && checkState?.key !== checkKey
    const checkResult = canRunCheck ? (checkState?.result ?? null) : null
    const checkError = canRunCheck && checkState?.key === checkKey ? checkState.error : null

    const customerOptions = useMemo(
        () => customers.map(c => ({ id: c.id, name: `${c.fullName} (#${c.code})` })),
        [customers]
    )

    function toggleService(id: string) {
        const next = watchedServices.includes(id)
            ? watchedServices.filter(item => item !== id)
            : [...watchedServices, id]
        setValue('serviceIds', next, { shouldValidate: true })
    }

    const onSubmit = handleSubmit(async values => {
        setBusy(true)
        setSubmitError(null)
        try {
            await api.create({
                requestId,
                customerId: values.customerMode === 'existing' ? values.customerId : null,
                customer:
                    values.customerMode === 'new'
                        ? {
                              fullName: values.customerFullName.trim(),
                              phone: values.customerPhone.trim() || null,
                              email: values.customerEmail.trim() || null,
                          }
                        : null,
                employeeId: values.employeeId || null,
                localStart: `${values.date}T${values.startTime}:00`,
                localEnd: values.endTime ? `${values.date}T${values.endTime}:00` : null,
                serviceIds: values.serviceIds,
                confirm: !!values.employeeId && capabilities.canConfirm && values.confirm,
                notes: values.notes.trim() || null,
            })
            setRequestId(crypto.randomUUID())
            onMutated(copy.feedback.created)
            onClose()
        } catch (err) {
            setSubmitError(err)
        } finally {
            setBusy(false)
        }
    })

    return (
        <Modal
            open
            size="wide"
            title={copy.editor.createTitle}
            closeLabel={copy.actions.close}
            onClose={onClose}
            busy={busy}
            actions={
                <>
                    <Button onClick={onClose} disabled={busy}>
                        {copy.actions.close}
                    </Button>
                    <Button variant="contained" onClick={() => void onSubmit()} disabled={busy}>
                        {copy.actions.create}
                    </Button>
                </>
            }
        >
            <form
                className="appointment-editor__form"
                onSubmit={e => {
                    e.preventDefault()
                    void onSubmit()
                }}
                noValidate
            >
                {!!submitError && (
                    <Toast keepMessage severity="error">
                        {appointmentErrorMessage(submitError, language)}
                    </Toast>
                )}

                {capabilities.canViewCustomers && capabilities.canAddCustomer && (
                    <Controller
                        control={control}
                        name="customerMode"
                        render={({ field }) => (
                            <ToggleButtonGroup
                                exclusive
                                size="small"
                                value={field.value}
                                onChange={(_, value) => {
                                    if (value) field.onChange(value)
                                }}
                            >
                                <ToggleButton value="existing">{copy.editor.customerModeExisting}</ToggleButton>
                                <ToggleButton value="new">{copy.editor.customerModeNew}</ToggleButton>
                            </ToggleButtonGroup>
                        )}
                    />
                )}

                {customerMode === 'existing' ? (
                    <Controller
                        control={control}
                        name="customerId"
                        render={({ field }) => (
                            <SelectField
                                label={copy.editor.customer}
                                options={customerOptions}
                                value={field.value}
                                onChange={field.onChange}
                                onBlur={field.onBlur}
                                inputRef={field.ref}
                                name={field.name}
                                error={!!errors.customerId}
                                helperText={validationText(errors.customerId?.message, language)}
                            />
                        )}
                    />
                ) : (
                    <div className="appointment-editor__grid">
                        <Controller
                            control={control}
                            name="customerFullName"
                            render={({ field }) => (
                                <InputField
                                    {...field}
                                    label={copy.editor.customerFullName}
                                    error={!!errors.customerFullName}
                                    helperText={validationText(errors.customerFullName?.message, language)}
                                    required
                                />
                            )}
                        />
                        <Controller
                            control={control}
                            name="customerPhone"
                            render={({ field }) => (
                                <InputField
                                    {...field}
                                    label={copy.editor.customerPhone}
                                    error={!!errors.customerPhone}
                                    helperText={validationText(errors.customerPhone?.message, language)}
                                />
                            )}
                        />
                        <Controller
                            control={control}
                            name="customerEmail"
                            render={({ field }) => (
                                <InputField {...field} label={copy.editor.customerEmail} type="email" />
                            )}
                        />
                    </div>
                )}

                <div className="appointment-editor__services">
                    <Typography variant="subtitle2">{copy.editor.services}</Typography>
                    <div className="appointment-editor__service-chips">
                        {services.map(svc => {
                            const selected = watchedServices.includes(svc.id)
                            return (
                                <Chip
                                    key={svc.id}
                                    label={svc.name}
                                    color={selected ? 'primary' : 'default'}
                                    variant={selected ? 'filled' : 'outlined'}
                                    onClick={() => toggleService(svc.id)}
                                />
                            )
                        })}
                    </div>
                    {errors.serviceIds && (
                        <Typography variant="caption" color="error">
                            {validationText(errors.serviceIds.message, language)}
                        </Typography>
                    )}
                </div>

                <div className="appointment-editor__grid">
                    <Controller
                        control={control}
                        name="date"
                        render={({ field }) => (
                            <DateField
                                label={copy.editor.date}
                                value={field.value}
                                onChange={field.onChange}
                                onBlur={field.onBlur}
                                inputRef={field.ref}
                                name={field.name}
                                error={!!errors.date}
                                helperText={validationText(errors.date?.message, language)}
                                required
                            />
                        )}
                    />
                    <Controller
                        control={control}
                        name="startTime"
                        render={({ field }) => (
                            <TimeField
                                label={copy.editor.startTime}
                                value={field.value}
                                onChange={field.onChange}
                                onBlur={field.onBlur}
                                inputRef={field.ref}
                                name={field.name}
                                error={!!errors.startTime}
                                helperText={validationText(errors.startTime?.message, language)}
                                required
                            />
                        )}
                    />
                    <Controller
                        control={control}
                        name="endTime"
                        render={({ field }) => (
                            <TimeField
                                label={copy.editor.endTime}
                                value={field.value}
                                onChange={field.onChange}
                                onBlur={field.onBlur}
                                inputRef={field.ref}
                                name={field.name}
                                clearable
                                error={!!errors.endTime}
                                helperText={
                                    validationText(errors.endTime?.message, language) ?? copy.editor.endTimeHint
                                }
                            />
                        )}
                    />
                </div>

                <AvailabilityDiagnostics
                    loading={checkLoading}
                    result={checkResult}
                    error={checkError}
                    selectedEmployeeId={watchedEmployee}
                    onSelectEmployee={id => setValue('employeeId', id, { shouldValidate: true })}
                    allowUnassigned
                />

                {capabilities.canConfirm && watchedEmployee && (
                    <Controller
                        control={control}
                        name="confirm"
                        render={({ field }) => (
                            <FormControlLabel
                                control={<Checkbox checked={field.value} onChange={(_, v) => field.onChange(v)} />}
                                label={copy.editor.confirmNow}
                            />
                        )}
                    />
                )}

                <Controller
                    control={control}
                    name="notes"
                    render={({ field }) => (
                        <InputField
                            {...field}
                            label={copy.editor.notes}
                            multiline
                            minRows={2}
                            error={!!errors.notes}
                            helperText={validationText(errors.notes?.message, language)}
                        />
                    )}
                />
            </form>
        </Modal>
    )
}

function ViewAppointmentContent({
    appointmentId,
    initialSection,
    branchTimeZone,
    api,
    services,
    capabilities,
    onClose,
    onMutated,
}: {
    appointmentId: string
    initialSection?: EditorSection
    branchTimeZone: string
    api: AppointmentsApi
    services: readonly ServiceRow[]
    capabilities: Capabilities
    onClose: () => void
    onMutated: (message: string) => void
}) {
    const { language } = useLanguage()
    const copy = appointmentMessages[language]
    const [loadState, setLoadState] = useState<{
        key: string
        appointment: AppointmentView | null
        error: unknown
    } | null>(null)
    const [reloadTick, setReloadTick] = useState(0)
    const [section, setSection] = useState<EditorSection>(initialSection ?? 'details')
    const [actionError, setActionError] = useState<unknown>(null)
    const [busy, setBusy] = useState(false)

    const [assignCheckState, setAssignCheckState] = useState<{
        key: string
        result: CheckAppointmentResult | null
        error: string | null
    } | null>(null)

    const rescheduleForm = useForm<RescheduleAppointmentFormValues>({
        resolver: zodResolver(rescheduleAppointmentSchema),
        defaultValues: { date: '', startTime: '', endTime: '', serviceIds: [] },
    })
    const resetReschedule = rescheduleForm.reset

    const assignForm = useForm<AssignAppointmentFormValues>({
        resolver: zodResolver(assignAppointmentSchema),
        defaultValues: { employeeId: '', confirm: false },
    })
    const resetAssign = assignForm.reset

    const cancelForm = useForm<CancelAppointmentFormValues>({
        resolver: zodResolver(cancelAppointmentSchema),
        defaultValues: { reason: '' },
    })
    const resetCancel = cancelForm.reset

    const loadKey = `${appointmentId}|${reloadTick}`

    useEffect(() => {
        const controller = new AbortController()
        void api
            .get(appointmentId, controller.signal)
            .then(data => {
                if (controller.signal.aborted) return
                setLoadState({ key: loadKey, appointment: data, error: null })
                const start = splitLocalDateTime(data.localStart)
                const end = splitLocalDateTime(data.localServiceEnd)
                resetReschedule({
                    date: start.date,
                    startTime: start.time,
                    endTime: start.date === end.date ? end.time : '',
                    serviceIds: data.serviceIds,
                })
                // Never auto-select silently when pending_assignment so manager must choose explicitly.
                resetAssign({ employeeId: data.employeeId ?? '', confirm: false })
                resetCancel({ reason: '' })
            })
            .catch(err => {
                if (controller.signal.aborted) return
                setLoadState({ key: loadKey, appointment: null, error: err })
            })
        return () => controller.abort()
    }, [api, appointmentId, loadKey, resetReschedule, resetAssign, resetCancel])

    const loading = loadState?.key !== loadKey
    const appointment = loadState?.key === loadKey ? loadState.appointment : null
    const loadError = loadState?.key === loadKey ? loadState.error : null

    const shouldRunAssignCheck =
        section === 'assign' && !!appointment && appointment.status !== 'cancelled' && capabilities.canAssign
    const assignCheckKey = shouldRunAssignCheck ? `${appointment.id}|${appointment.version}|${language}` : ''

    useEffect(() => {
        if (!shouldRunAssignCheck || !appointment) return
        const controller = new AbortController()
        void api
            .check(
                {
                    localStart: `${appointment.localStart}:00`,
                    localEnd: `${appointment.localServiceEnd}:00`,
                    serviceIds: appointment.serviceIds,
                    excludeAppointmentId: appointment.id,
                },
                controller.signal
            )
            .then(res => {
                if (!controller.signal.aborted) {
                    setAssignCheckState({ key: assignCheckKey, result: res, error: null })
                }
            })
            .catch(err => {
                if (!controller.signal.aborted) {
                    setAssignCheckState({
                        key: assignCheckKey,
                        result: null,
                        error: appointmentErrorMessage(err, language),
                    })
                }
            })
        return () => controller.abort()
    }, [shouldRunAssignCheck, assignCheckKey, appointment, api, language])

    const assignCheckLoading = shouldRunAssignCheck && assignCheckState?.key !== assignCheckKey
    const assignCheck = shouldRunAssignCheck ? (assignCheckState?.result ?? null) : null
    const assignCheckError =
        shouldRunAssignCheck && assignCheckState?.key === assignCheckKey ? assignCheckState.error : null

    function setAppointment(updated: AppointmentView) {
        setLoadState({ key: loadKey, appointment: updated, error: null })
    }

    const isActive = !!appointment && appointment.status !== 'cancelled'
    const isReadOnly =
        !capabilities.canEdit && !capabilities.canAssign && !capabilities.canConfirm && !capabilities.canCancel
    const staleVersion = extractErrorCode(actionError) === 'appointments.stale_version'

    const watchedRescheduleServices = useWatch({ control: rescheduleForm.control, name: 'serviceIds' })
    const watchedAssignEmployee = useWatch({ control: assignForm.control, name: 'employeeId' })

    async function handleConfirmNow() {
        if (!appointment) return
        setBusy(true)
        setActionError(null)
        try {
            const updated = await api.confirm(appointment.id, appointment.version)
            setAppointment(updated)
            onMutated(copy.feedback.confirmed)
        } catch (err) {
            setActionError(err)
        } finally {
            setBusy(false)
        }
    }

    const handleReschedule = rescheduleForm.handleSubmit(async values => {
        if (!appointment) return
        setBusy(true)
        setActionError(null)
        try {
            const updated = await api.move(appointment.id, {
                expectedVersion: appointment.version,
                localStart: `${values.date}T${values.startTime}:00`,
                localEnd: values.endTime ? `${values.date}T${values.endTime}:00` : null,
                serviceIds: values.serviceIds,
            })
            setAppointment(updated)
            onMutated(copy.feedback.moved)
            setSection('details')
        } catch (err) {
            setActionError(err)
        } finally {
            setBusy(false)
        }
    })

    const handleAssign = assignForm.handleSubmit(async values => {
        if (!appointment) return
        setBusy(true)
        setActionError(null)
        try {
            const updated = await api.assign(appointment.id, {
                expectedVersion: appointment.version,
                employeeId: values.employeeId,
                confirm: capabilities.canConfirm && values.confirm,
            })
            setAppointment(updated)
            onMutated(copy.feedback.assigned)
            setSection('details')
        } catch (err) {
            setActionError(err)
        } finally {
            setBusy(false)
        }
    })

    const handleCancel = cancelForm.handleSubmit(async values => {
        if (!appointment) return
        setBusy(true)
        setActionError(null)
        try {
            const updated = await api.cancel(appointment.id, appointment.version, values.reason.trim() || null)
            setAppointment(updated)
            onMutated(copy.feedback.cancelled)
            setSection('details')
        } catch (err) {
            setActionError(err)
        } finally {
            setBusy(false)
        }
    })

    const tz = appointment?.branchTimeZone || branchTimeZone

    return (
        <Modal
            open
            size="wide"
            title={copy.editor.editTitle}
            closeLabel={copy.actions.close}
            onClose={onClose}
            busy={busy}
            actions={
                <>
                    {staleVersion && (
                        <Button
                            variant="outlined"
                            onClick={() => {
                                setActionError(null)
                                setReloadTick(t => t + 1)
                            }}
                            disabled={busy}
                        >
                            {copy.actions.reloadLatest}
                        </Button>
                    )}
                    <Button onClick={onClose} disabled={busy}>
                        {copy.actions.close}
                    </Button>
                </>
            }
        >
            {loading ? (
                <Stack alignItems="center" py={4}>
                    <CircularProgress size={28} />
                </Stack>
            ) : loadError || !appointment ? (
                <Toast keepMessage severity="error">
                    {appointmentErrorMessage(loadError, language)}
                </Toast>
            ) : (
                <div className="appointment-editor__view">
                    {isReadOnly && (
                        <Alert severity="info" variant="outlined">
                            {copy.editor.readOnlyNotice}
                        </Alert>
                    )}

                    {!!actionError && (
                        <Toast keepMessage severity="error">
                            {appointmentErrorMessage(actionError, language)}
                        </Toast>
                    )}

                    <div className="appointment-editor__header-summary">
                        <div>
                            <Typography variant="h6">
                                {appointment.customerName} (#{appointment.customerCode})
                            </Typography>
                            <Typography variant="body2" color="text.secondary">
                                {formatLocalRange(appointment.localStart, appointment.localServiceEnd, language)} ·{' '}
                                {copy.editor.durationSummary(appointment.durationMinutes, appointment.cleanupMinutes)}
                            </Typography>
                        </div>
                        <Stack direction="row" spacing={1} alignItems="center">
                            <Chip
                                size="small"
                                color={statusChipColor(appointment.status)}
                                label={copy.statuses[appointment.status]}
                            />
                            {appointment.status === 'pending_confirmation' && capabilities.canConfirm && (
                                <Button
                                    size="small"
                                    variant="contained"
                                    onClick={() => void handleConfirmNow()}
                                    disabled={busy}
                                >
                                    {copy.actions.confirm}
                                </Button>
                            )}
                        </Stack>
                    </div>

                    <Tabs
                        aria-label={copy.editor.editTitle}
                        value={section}
                        onChange={(_, value: EditorSection) => {
                            setActionError(null)
                            setSection(value)
                        }}
                    >
                        <Tab value="details" icon={<InfoOutlined />} label={copy.editor.sections.details} />
                        {isActive && capabilities.canEdit && (
                            <Tab
                                value="reschedule"
                                icon={<EventRepeatOutlined />}
                                label={copy.editor.sections.reschedule}
                            />
                        )}
                        {isActive && capabilities.canAssign && (
                            <Tab value="assign" icon={<PersonAddAltRounded />} label={copy.editor.sections.assign} />
                        )}
                        {isActive && capabilities.canCancel && (
                            <Tab value="cancel" icon={<EventBusyOutlined />} label={copy.editor.sections.cancel} />
                        )}
                        <Tab value="history" icon={<HistoryRounded />} label={copy.editor.sections.history} />
                    </Tabs>

                    {section === 'details' && (
                        <Stack spacing={1.5} className="appointment-editor__section">
                            <Typography variant="body2">
                                <strong>{copy.table.employee}:</strong>{' '}
                                {appointment.employeeName
                                    ? `${appointment.employeeName} (${appointment.employeeCode})`
                                    : copy.table.unassigned}
                            </Typography>
                            <Typography variant="body2">
                                <strong>{copy.table.services}:</strong>{' '}
                                {(appointment.services ?? []).map(s => s.name).join(', ')}
                            </Typography>
                            {appointment.notes && (
                                <Typography variant="body2">
                                    <strong>{copy.editor.notes}:</strong> {appointment.notes}
                                </Typography>
                            )}
                            <Typography variant="caption" color="text.secondary">
                                {copy.editor.customerLockedNotice}
                            </Typography>
                        </Stack>
                    )}

                    {section === 'reschedule' && isActive && capabilities.canEdit && (
                        <form
                            className="appointment-editor__section"
                            onSubmit={e => {
                                e.preventDefault()
                                void handleReschedule()
                            }}
                            noValidate
                        >
                            <div className="appointment-editor__services">
                                <Typography variant="subtitle2">{copy.editor.services}</Typography>
                                <div className="appointment-editor__service-chips">
                                    {services.map(svc => {
                                        const selected = watchedRescheduleServices.includes(svc.id)
                                        return (
                                            <Chip
                                                key={svc.id}
                                                label={svc.name}
                                                color={selected ? 'primary' : 'default'}
                                                variant={selected ? 'filled' : 'outlined'}
                                                onClick={() => {
                                                    const next = selected
                                                        ? watchedRescheduleServices.filter(i => i !== svc.id)
                                                        : [...watchedRescheduleServices, svc.id]
                                                    rescheduleForm.setValue('serviceIds', next, {
                                                        shouldValidate: true,
                                                    })
                                                }}
                                            />
                                        )
                                    })}
                                </div>
                            </div>
                            <div className="appointment-editor__grid">
                                <Controller
                                    control={rescheduleForm.control}
                                    name="date"
                                    render={({ field }) => (
                                        <DateField
                                            label={copy.editor.date}
                                            value={field.value}
                                            onChange={field.onChange}
                                            onBlur={field.onBlur}
                                            inputRef={field.ref}
                                            name={field.name}
                                            error={!!rescheduleForm.formState.errors.date}
                                            helperText={validationText(
                                                rescheduleForm.formState.errors.date?.message,
                                                language
                                            )}
                                            required
                                        />
                                    )}
                                />
                                <Controller
                                    control={rescheduleForm.control}
                                    name="startTime"
                                    render={({ field }) => (
                                        <TimeField
                                            label={copy.editor.startTime}
                                            value={field.value}
                                            onChange={field.onChange}
                                            onBlur={field.onBlur}
                                            inputRef={field.ref}
                                            name={field.name}
                                            error={!!rescheduleForm.formState.errors.startTime}
                                            helperText={validationText(
                                                rescheduleForm.formState.errors.startTime?.message,
                                                language
                                            )}
                                            required
                                        />
                                    )}
                                />
                                <Controller
                                    control={rescheduleForm.control}
                                    name="endTime"
                                    render={({ field }) => (
                                        <TimeField
                                            label={copy.editor.endTime}
                                            value={field.value}
                                            onChange={field.onChange}
                                            onBlur={field.onBlur}
                                            inputRef={field.ref}
                                            name={field.name}
                                            clearable
                                            error={!!rescheduleForm.formState.errors.endTime}
                                            helperText={
                                                validationText(
                                                    rescheduleForm.formState.errors.endTime?.message,
                                                    language
                                                ) ?? copy.editor.endTimeHint
                                            }
                                        />
                                    )}
                                />
                            </div>
                            <Stack direction="row" justifyContent="flex-end">
                                <Button type="submit" variant="contained" disabled={busy}>
                                    {copy.actions.reschedule}
                                </Button>
                            </Stack>
                        </form>
                    )}

                    {section === 'assign' && isActive && capabilities.canAssign && (
                        <form
                            className="appointment-editor__section"
                            onSubmit={e => {
                                e.preventDefault()
                                void handleAssign()
                            }}
                            noValidate
                        >
                            <AvailabilityDiagnostics
                                loading={assignCheckLoading}
                                result={assignCheck}
                                error={assignCheckError}
                                selectedEmployeeId={watchedAssignEmployee}
                                onSelectEmployee={id => assignForm.setValue('employeeId', id, { shouldValidate: true })}
                                allowUnassigned={false}
                                requireExplicitSingle
                            />
                            {assignForm.formState.errors.employeeId && (
                                <Typography variant="caption" color="error">
                                    {validationText(assignForm.formState.errors.employeeId.message, language)}
                                </Typography>
                            )}
                            {capabilities.canConfirm && (
                                <Controller
                                    control={assignForm.control}
                                    name="confirm"
                                    render={({ field }) => (
                                        <FormControlLabel
                                            control={
                                                <Checkbox
                                                    checked={field.value}
                                                    onChange={(_, v) => field.onChange(v)}
                                                />
                                            }
                                            label={copy.editor.confirmNow}
                                        />
                                    )}
                                />
                            )}
                            <Stack direction="row" justifyContent="flex-end">
                                <Button type="submit" variant="contained" disabled={busy || !watchedAssignEmployee}>
                                    {copy.actions.assign}
                                </Button>
                            </Stack>
                        </form>
                    )}

                    {section === 'cancel' && isActive && capabilities.canCancel && (
                        <form
                            className="appointment-editor__section"
                            onSubmit={e => {
                                e.preventDefault()
                                void handleCancel()
                            }}
                            noValidate
                        >
                            <Typography variant="body2" color="text.secondary">
                                {copy.editor.cancelHint}
                            </Typography>
                            <Controller
                                control={cancelForm.control}
                                name="reason"
                                render={({ field }) => (
                                    <InputField
                                        {...field}
                                        label={copy.editor.cancelReason}
                                        multiline
                                        minRows={2}
                                        error={!!cancelForm.formState.errors.reason}
                                        helperText={validationText(
                                            cancelForm.formState.errors.reason?.message,
                                            language
                                        )}
                                    />
                                )}
                            />
                            <Stack direction="row" justifyContent="flex-end">
                                <Button type="submit" color="error" variant="contained" disabled={busy}>
                                    {copy.actions.cancelAppointment}
                                </Button>
                            </Stack>
                        </form>
                    )}

                    {section === 'history' && (
                        <div className="appointment-editor__section">
                            {appointment.history.length === 0 ? (
                                <Typography variant="body2" color="text.secondary">
                                    {copy.editor.noHistory}
                                </Typography>
                            ) : (
                                <ul className="appointment-editor__history">
                                    {appointment.history.map(entry => (
                                        <li key={entry.id} className="appointment-editor__history-item">
                                            <div className="appointment-editor__history-head">
                                                <strong>
                                                    {copy.historyEvents[entry.eventType] ?? entry.eventType}
                                                </strong>
                                                <Typography variant="caption" color="text.secondary">
                                                    {formatBranchInstant(entry.occurredAt, tz, language)}
                                                </Typography>
                                            </div>
                                            <Typography variant="body2" color="text.secondary">
                                                {entry.previousStatus
                                                    ? `${copy.statuses[entry.previousStatus]} → ${copy.statuses[entry.newStatus]}`
                                                    : copy.statuses[entry.newStatus]}
                                            </Typography>
                                            {entry.reason && (
                                                <Typography
                                                    variant="body2"
                                                    className="appointment-editor__history-reason"
                                                >
                                                    {entry.reason}
                                                </Typography>
                                            )}
                                        </li>
                                    ))}
                                </ul>
                            )}
                        </div>
                    )}
                </div>
            )}
        </Modal>
    )
}

export function AppointmentEditorModal(props: Props) {
    if (!props.open || !props.target) return null
    if (props.target.mode === 'create') {
        return (
            <CreateAppointmentContent
                key={`create-${props.target.initialDate ?? ''}-${props.target.initialStartTime ?? ''}`}
                organizationId={props.organizationId}
                branchId={props.branchId}
                branchTimeZone={props.branchTimeZone}
                api={props.api}
                services={props.services}
                capabilities={props.capabilities}
                initialDate={props.target.initialDate}
                initialStartTime={props.target.initialStartTime}
                initialEndTime={props.target.initialEndTime}
                onClose={props.onClose}
                onMutated={props.onMutated}
            />
        )
    }
    return (
        <ViewAppointmentContent
            key={`view-${props.target.appointmentId}-${props.target.initialSection ?? 'details'}`}
            appointmentId={props.target.appointmentId}
            initialSection={props.target.initialSection}
            branchTimeZone={props.branchTimeZone}
            api={props.api}
            services={props.services}
            capabilities={props.capabilities}
            onClose={props.onClose}
            onMutated={props.onMutated}
        />
    )
}
