import HistoryRounded from '@mui/icons-material/HistoryRounded'
import EventBusyOutlined from '@mui/icons-material/EventBusyOutlined'
import InfoOutlined from '@mui/icons-material/InfoOutlined'
import { isTransientRequestError } from '@/api/client'
import { useCallback, useEffect, useMemo, useState } from 'react'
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
    AppointmentView,
    CheckAppointmentResult,
    CreateAppointmentRequest,
} from '@/api/appointments'
import { customerApi } from '@/api/customers'
import type { ServiceRow } from '@/api/services'
import { DateField } from '@/components/DateField/DateField'
import { InputField } from '@/components/InputField/InputField'
import { Modal } from '@/components/Modal/Modal'
import { SelectField } from '@/components/SelectField/SelectField'
import { TimeField } from '@/components/TimeField/TimeField'
import { Toast } from '@/components/Toast/Toast'
import {
    cancelAppointmentSchema,
    appointmentFormSchema,
    appointmentScheduleSchema,
    type CancelAppointmentFormValues,
    type AppointmentFormValues,
} from '@/features/appointments/schemas/appointment'
import { appointmentErrorMessage, extractErrorCode, validationText } from '@/features/appointments/utils/errorMessage'
import { statusColor } from '@/features/appointments/utils/statusColor'
import { AppointmentReadStatus } from '@/features/appointments/components/AppointmentReadStatus/AppointmentReadStatus'
import { useScopedRead } from '@/hooks/useScopedRead'
import { useLanguage } from '@/hooks/useLanguage'
import { appointmentMessages } from '@/locales/appointments'
import { branchDate, formatBranchInstant, formatLocalRange, splitLocalDateTime } from '@/utils/branchDate'
import './AppointmentEditorModal.scss'

type EditorSection = 'details' | 'cancel' | 'history'

export type EditorTarget =
    | { mode: 'create'; initialDate?: string; initialStartTime?: string; initialEndTime?: string }
    | { mode: 'view'; appointmentId: string }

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
    servicesRead: ReturnType<typeof useScopedRead<ServiceRow[]>>
    capabilities: Capabilities
    onClose: () => void
    onReconciled: (appointmentId: string) => void
    onMutated: (feedbackMessage: string) => void
}

function EmployeeOptions({
    loading,
    result,
    error,
    selectedEmployeeId,
    onSelectEmployee,
    allowUnassigned,
    retry,
    busy,
}: {
    loading: boolean
    result: CheckAppointmentResult | null
    error: string | null
    selectedEmployeeId: string
    onSelectEmployee: (id: string) => void
    allowUnassigned: boolean
    retry: () => void
    busy: boolean
}) {
    const { language } = useLanguage()
    const copy = appointmentMessages[language]

    if (loading) {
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

    if (error) {
        return (
            <Alert
                severity="warning"
                variant="outlined"
                action={<Button onClick={retry}>{copy.actions.refresh}</Button>}
            >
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

    return (
        <div className="appointment-editor__availability">
            <Typography variant="caption" color="text.secondary">
                {copy.editor.durationSummary(durationMins, cleanupMins)}
            </Typography>
            {!allowUnassigned && result.eligibleEmployees.length === 1 && !selectedEmployeeId && (
                <Alert severity="info" variant="outlined" className="appointment-editor__single-hint">
                    {copy.editor.singleEligibleHint}
                </Alert>
            )}

            {result.eligibleEmployees.length > 0 && (
                <Typography variant="subtitle2" className="appointment-editor__group-title">
                    {copy.editor.eligibleHeading}
                </Typography>
            )}

            <RadioGroup
                aria-label={copy.editor.eligibleHeading}
                value={selectedEmployeeId}
                onChange={event => onSelectEmployee(event.target.value)}
            >
                {allowUnassigned && result.hasUnassignedPlace && (
                    <FormControlLabel
                        value=""
                        control={<Radio size="small" />}
                        disabled={busy}
                        label={copy.editor.leaveUnassigned}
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
                            disabled={busy}
                            control={<Radio size="small" />}
                            label={`${emp.fullName} (${emp.code})`}
                        />
                    ))
                )}
            </RadioGroup>
        </div>
    )
}

function appointmentValues(appointment: AppointmentView): AppointmentFormValues {
    const start = splitLocalDateTime(appointment.localStart)
    const end = splitLocalDateTime(appointment.localServiceEnd)
    return {
        customerMode: 'existing',
        customerId: appointment.customerId,
        customerFullName: '',
        customerPhone: '',
        customerEmail: '',
        serviceIds: appointment.serviceIds,
        date: start.date,
        startTime: start.time,
        endTime: start.date === end.date ? end.time : '',
        employeeId: appointment.employeeId ?? '',
        confirm: false,
        notes: appointment.notes ?? '',
    }
}

function AppointmentForm({
    target,
    organizationId,
    branchId,
    branchTimeZone,
    api,
    servicesRead,
    capabilities,
    onClose,
    onMutated,
    onReconciled,
}: Omit<Props, 'open' | 'target'> & { target: EditorTarget }) {
    const { language } = useLanguage()
    const copy = appointmentMessages[language]
    const creating = target.mode === 'create'
    const appointmentId = creating ? undefined : target.appointmentId
    const [appointment, setAppointment] = useState<AppointmentView | null>(null)
    const [section, setSection] = useState<EditorSection>('details')
    const [loadError, setLoadError] = useState<unknown>(null)
    const [reloadTick, setReloadTick] = useState(0)
    const [actionError, setActionError] = useState<unknown>(null)
    const [busy, setBusy] = useState(false)
    const [requestId, setRequestId] = useState(() => crypto.randomUUID())
    const [uncertainBooking, setUncertainBooking] = useState<CreateAppointmentRequest>()
    const services = servicesRead.state.status === 'ready' ? servicesRead.state.data : []
    const [checkAttempt, setCheckAttempt] = useState(0)
    const retryCheck = () => setCheckAttempt(value => value + 1)
    const [checkState, setCheckState] = useState<{
        key: string
        result: CheckAppointmentResult | null
        error: string | null
    } | null>(null)
    const {
        control,
        handleSubmit,
        setValue,
        reset,
        formState: { errors, dirtyFields },
    } = useForm<AppointmentFormValues>({
        resolver: zodResolver(appointmentFormSchema),
        mode: 'onTouched',
        defaultValues: {
            customerMode: capabilities.canViewCustomers ? 'existing' : 'new',
            customerId: '',
            customerFullName: '',
            customerPhone: '',
            customerEmail: '',
            serviceIds: services.length === 1 ? [services[0].id] : [],
            date: (creating && target.initialDate) || branchDate(branchTimeZone),
            startTime: (creating && target.initialStartTime) || '10:00',
            endTime: (creating && target.initialEndTime) || '',
            employeeId: '',
            confirm: false,
            notes: '',
        },
    })
    const cancelForm = useForm<CancelAppointmentFormValues>({
        resolver: zodResolver(cancelAppointmentSchema),
        defaultValues: { reason: '' },
    })
    useEffect(() => {
        if (!appointmentId) return
        const controller = new AbortController()
        void api
            .get(appointmentId, controller.signal)
            .then(data => {
                if (controller.signal.aborted) return
                reset(appointmentValues(data))
                setAppointment(data)
            })
            .catch(error => {
                if (!controller.signal.aborted) setLoadError(error)
            })
        return () => controller.abort()
    }, [api, appointmentId, reloadTick, reset])

    const active = !!appointment && appointment.status !== 'cancelled'
    const canAssign = active && capabilities.canAssign
    const canMove = active && capabilities.canEdit
    const canCancel = active && capabilities.canCancel
    const canConfirm = appointment?.status === 'pending_confirmation' && capabilities.canConfirm
    const readOnly = !!appointment && !canMove && !canAssign && !canCancel && !canConfirm
    const staleVersion = !creating && extractErrorCode(actionError) === 'appointments.stale_version'
    const tz = appointment?.branchTimeZone || branchTimeZone
    const customerMode = useWatch({ control, name: 'customerMode' })
    const watchedServices = useWatch({ control, name: 'serviceIds' })
    const watchedDate = useWatch({ control, name: 'date' })
    const watchedStart = useWatch({ control, name: 'startTime' })
    const watchedEnd = useWatch({ control, name: 'endTime' })
    const watchedEmployee = useWatch({ control, name: 'employeeId' })

    const loadCustomers = useCallback(
        (signal: AbortSignal) => customerApi(organizationId, branchId).list('', signal),
        [organizationId, branchId]
    )
    const customers = useScopedRead(
        JSON.stringify([organizationId, branchId, capabilities.canViewCustomers]),
        creating && capabilities.canViewCustomers ? loadCustomers : null
    )

    // Moving and assigning are separate, versioned operations. Only submit the change shown on the action button.
    const scheduleChanged =
        canMove && !!(dirtyFields.date || dirtyFields.startTime || dirtyFields.endTime || dirtyFields.serviceIds)
    const employeeChanged = canAssign && watchedEmployee !== (appointment?.employeeId ?? '')
    const editableSchedule = !busy && (creating || (canMove && !employeeChanged))
    const choosingEmployee = creating || (canAssign && !scheduleChanged)
    const showConfirmOption = capabilities.canConfirm && (creating || employeeChanged)
    const originalEnd = appointment && !scheduleChanged ? splitLocalDateTime(appointment.localServiceEnd) : undefined
    const localEnd = originalEnd
        ? `${originalEnd.date}T${originalEnd.time}:00`
        : watchedEnd
          ? `${watchedDate}T${watchedEnd}:00`
          : null
    const canRunCheck =
        !uncertainBooking &&
        (choosingEmployee || scheduleChanged) &&
        appointmentScheduleSchema.safeParse({
            date: watchedDate,
            startTime: watchedStart,
            endTime: watchedEnd,
            serviceIds: watchedServices,
        }).success
    const checkKey = canRunCheck
        ? JSON.stringify([
              appointmentId,
              appointment?.version,
              checkAttempt,
              watchedDate,
              watchedStart,
              localEnd,
              watchedServices,
              language,
          ])
        : ''

    useEffect(() => {
        if (!canRunCheck) return
        const controller = new AbortController()
        const timer = window.setTimeout(() => {
            void api
                .check(
                    {
                        localStart: `${watchedDate}T${watchedStart}:00`,
                        localEnd,
                        excludeAppointmentId: appointmentId,
                        serviceIds: watchedServices,
                    },
                    controller.signal
                )
                .then(res => {
                    if (!controller.signal.aborted) {
                        setCheckState({ key: checkKey, result: res, error: null })
                    }
                })
                .catch(err => {
                    if (!controller.signal.aborted) {
                        setCheckState({ key: checkKey, result: null, error: appointmentErrorMessage(err, language) })
                    }
                })
        }, 180)

        return () => {
            window.clearTimeout(timer)
            controller.abort()
        }
    }, [
        api,
        canRunCheck,
        checkKey,
        appointmentId,
        appointment?.version,
        watchedDate,
        watchedStart,
        localEnd,
        watchedServices,
        language,
    ])

    const checkLoading = canRunCheck && checkState?.key !== checkKey
    const checkResult = canRunCheck && checkState?.key === checkKey ? (checkState?.result ?? null) : null
    const checkError = canRunCheck && checkState?.key === checkKey ? checkState.error : null

    const customerOptions = useMemo(
        () =>
            customers.state.status === 'ready'
                ? customers.state.data.map(c => ({ id: c.id, name: `${c.fullName} (#${c.code})` }))
                : [],
        [customers.state]
    )

    function toggleService(id: string) {
        const next = watchedServices.includes(id)
            ? watchedServices.filter(item => item !== id)
            : [...watchedServices, id]
        setValue('serviceIds', next, { shouldValidate: true, shouldDirty: true })
    }

    const eligible = !!checkResult?.eligibleEmployees.some(employee => employee.id === watchedEmployee)
    const hasPlace = watchedEmployee ? eligible : !!checkResult?.hasUnassignedPlace
    const canSave = creating
        ? capabilities.canCreate &&
          hasPlace &&
          servicesRead.state.status === 'ready' &&
          (customerMode === 'existing' ? customers.state.status === 'ready' : capabilities.canAddCustomer)
        : scheduleChanged
          ? hasPlace
          : employeeChanged && eligible
    const showSave = creating || scheduleChanged || employeeChanged || (!canConfirm && (canMove || canAssign))
    const saveLabel = creating
        ? copy.actions.create
        : scheduleChanged
          ? copy.actions.reschedule
          : employeeChanged || !appointment?.employeeId
            ? copy.actions.assign
            : copy.actions.save
    const serviceOptions = editableSchedule
        ? [...services, ...(appointment?.services ?? []).filter(s => !services.some(option => option.id === s.id))]
        : (appointment?.services ?? services.filter(s => watchedServices.includes(s.id)))

    async function createBooking(body: CreateAppointmentRequest) {
        if (busy || !capabilities.canCreate) return
        setBusy(true)
        setActionError(null)
        try {
            const saved = await api.create(body)
            if (uncertainBooking) onReconciled(saved.id)
            else onClose()
            onMutated(uncertainBooking ? copy.feedback.reconciled : copy.feedback.created)
        } catch (error) {
            // A rejected retry cannot disprove an earlier commit. Keep the original request locked.
            if (isTransientRequestError(error)) {
                setUncertainBooking(body)
            } else {
                if (!uncertainBooking) setRequestId(crypto.randomUUID())
                setActionError(error)
            }
        } finally {
            setBusy(false)
        }
    }

    async function mutate(request: () => Promise<AppointmentView>, feedback: string) {
        if (busy || staleVersion) return
        setBusy(true)
        setActionError(null)
        try {
            const updated = await request()
            reset(appointmentValues(updated))
            setAppointment(updated)
            cancelForm.reset()
            setSection('details')
            onMutated(feedback)
        } catch (err) {
            setActionError(err)
        } finally {
            setBusy(false)
        }
    }
    const onSubmit = handleSubmit(async values => {
        if (uncertainBooking || !canSave || section !== 'details') return
        const schedule = {
            localStart: `${values.date}T${values.startTime}:00`,
            localEnd,
            serviceIds: values.serviceIds,
        }
        if (creating) {
            await createBooking({
                ...schedule,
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
                confirm: !!values.employeeId && capabilities.canConfirm && values.confirm,
                notes: values.notes.trim() || null,
            })
        } else if (appointment && scheduleChanged) {
            await mutate(
                () => api.move(appointment.id, { expectedVersion: appointment.version, ...schedule }),
                copy.feedback.moved
            )
        } else if (appointment && employeeChanged && eligible) {
            await mutate(
                () =>
                    api.assign(appointment.id, {
                        expectedVersion: appointment.version,
                        employeeId: values.employeeId,
                        confirm: capabilities.canConfirm && values.confirm,
                    }),
                copy.feedback.assigned
            )
        }
    })
    const handleCancel = cancelForm.handleSubmit(async values => {
        if (appointment && canCancel)
            await mutate(
                () => api.cancel(appointment.id, appointment.version, values.reason.trim() || null),
                copy.feedback.cancelled
            )
    })

    const originalStart = uncertainBooking && splitLocalDateTime(uncertainBooking.localStart)
    return (
        <Modal
            open
            size="wide"
            title={creating ? copy.editor.createTitle : copy.editor.editTitle}
            headerActions={
                appointment && (
                    <Chip
                        size="small"
                        color={statusColor(appointment.status)}
                        label={copy.statuses[appointment.status]}
                    />
                )
            }
            closeLabel={copy.actions.close}
            onClose={onClose}
            busy={busy}
            actions={
                <>
                    {(staleVersion || !!loadError) && (
                        <Button
                            variant="outlined"
                            onClick={() => {
                                setActionError(null)
                                setLoadError(null)
                                setAppointment(null)
                                cancelForm.reset()
                                setSection('details')
                                setReloadTick(t => t + 1)
                            }}
                        >
                            {copy.actions.reloadLatest}
                        </Button>
                    )}
                    {section === 'details' && appointment && (scheduleChanged || employeeChanged) && (
                        <Button
                            disabled={busy}
                            onClick={() => {
                                reset(appointmentValues(appointment))
                                if (!staleVersion) setActionError(null)
                            }}
                        >
                            {copy.editor.discardChanges}
                        </Button>
                    )}
                    <Button onClick={onClose} disabled={busy}>
                        {copy.actions.close}
                    </Button>
                    {uncertainBooking && (
                        <Button
                            variant="contained"
                            disabled={busy || !capabilities.canCreate}
                            onClick={() => void createBooking(uncertainBooking)}
                        >
                            {copy.actions.retryBooking}
                        </Button>
                    )}
                    {!uncertainBooking && section === 'details' && showSave && (
                        <Button
                            variant="contained"
                            disabled={busy || !canSave || staleVersion}
                            onClick={() => void onSubmit()}
                        >
                            {saveLabel}
                        </Button>
                    )}
                    {section === 'details' && appointment && canConfirm && !showSave && (
                        <Button
                            variant="contained"
                            disabled={busy || staleVersion}
                            onClick={() =>
                                void mutate(
                                    () => api.confirm(appointment.id, appointment.version),
                                    copy.feedback.confirmed
                                )
                            }
                        >
                            {copy.actions.confirm}
                        </Button>
                    )}
                    {section === 'cancel' && canCancel && (
                        <Button
                            color="error"
                            variant="contained"
                            disabled={busy || staleVersion}
                            onClick={() => void handleCancel()}
                        >
                            {copy.actions.cancelAppointment}
                        </Button>
                    )}
                </>
            }
        >
            {originalStart ? (
                <Alert severity="warning">
                    {copy.editor.uncertainBooking(originalStart.date + ' · ' + originalStart.time)}
                    {!!actionError && <Typography>{appointmentErrorMessage(actionError, language)}</Typography>}
                </Alert>
            ) : loadError ? (
                <Alert severity="error">{appointmentErrorMessage(loadError, language)}</Alert>
            ) : !creating && !appointment ? (
                <Stack alignItems="center" py={4}>
                    <CircularProgress size={28} />
                </Stack>
            ) : (
                <div className="appointment-editor__view">
                    {appointment && (
                        <Tabs
                            value={section}
                            aria-label={copy.editor.editTitle}
                            onChange={(_, value: EditorSection) => {
                                if (!busy) setSection(value)
                            }}
                        >
                            <Tab value="details" icon={<InfoOutlined />} label={copy.editor.sections.details} />
                            {canCancel && (
                                <Tab value="cancel" icon={<EventBusyOutlined />} label={copy.editor.sections.cancel} />
                            )}
                            <Tab value="history" icon={<HistoryRounded />} label={copy.editor.sections.history} />
                        </Tabs>
                    )}
                    {!!actionError && (
                        <Toast keepMessage severity="error">
                            {appointmentErrorMessage(actionError, language)}
                        </Toast>
                    )}
                    {section === 'details' && (
                        <form className="appointment-editor__form" onSubmit={onSubmit} noValidate>
                            {readOnly && (
                                <Alert severity="info" variant="outlined">
                                    {copy.editor.readOnlyNotice}
                                </Alert>
                            )}
                            {appointment ? (
                                <InputField
                                    label={copy.editor.customer}
                                    value={`${appointment.customerName} (#${appointment.customerCode})`}
                                    slotProps={{ input: { readOnly: true } }}
                                />
                            ) : (
                                <>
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
                                                    <ToggleButton value="existing">
                                                        {copy.editor.customerModeExisting}
                                                    </ToggleButton>
                                                    <ToggleButton value="new">
                                                        {copy.editor.customerModeNew}
                                                    </ToggleButton>
                                                </ToggleButtonGroup>
                                            )}
                                        />
                                    )}

                                    {customerMode === 'existing' ? (
                                        <>
                                            <AppointmentReadStatus
                                                read={customers}
                                                label={copy.editor.customer}
                                                failure={copy.reads.customersFailed}
                                                empty={copy.reads.noCustomers}
                                            />
                                            <Controller
                                                control={control}
                                                name="customerId"
                                                render={({ field }) => (
                                                    <SelectField
                                                        label={copy.editor.customer}
                                                        disabled={!customerOptions.length}
                                                        options={customerOptions}
                                                        value={field.value}
                                                        onChange={field.onChange}
                                                        onBlur={field.onBlur}
                                                        inputRef={field.ref}
                                                        name={field.name}
                                                        error={!!errors.customerId}
                                                        helperText={validationText(
                                                            errors.customerId?.message,
                                                            language
                                                        )}
                                                    />
                                                )}
                                            />
                                        </>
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
                                                        helperText={validationText(
                                                            errors.customerFullName?.message,
                                                            language
                                                        )}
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
                                                        helperText={validationText(
                                                            errors.customerPhone?.message,
                                                            language
                                                        )}
                                                    />
                                                )}
                                            />
                                            <Controller
                                                control={control}
                                                name="customerEmail"
                                                render={({ field }) => (
                                                    <InputField
                                                        {...field}
                                                        label={copy.editor.customerEmail}
                                                        type="email"
                                                    />
                                                )}
                                            />
                                        </div>
                                    )}
                                </>
                            )}
                            <div className="appointment-editor__services">
                                <Typography variant="subtitle2">{copy.editor.services}</Typography>
                                {editableSchedule && (
                                    <AppointmentReadStatus
                                        read={servicesRead}
                                        label={copy.editor.services}
                                        failure={copy.reads.servicesFailed}
                                        empty={creating ? copy.reads.noServices : undefined}
                                    />
                                )}
                                <div className="appointment-editor__service-chips">
                                    {serviceOptions.map(svc => {
                                        const selected = watchedServices.includes(svc.id)
                                        return (
                                            <Chip
                                                key={svc.id}
                                                label={svc.name}
                                                color={selected ? 'primary' : 'default'}
                                                variant={selected ? 'filled' : 'outlined'}
                                                onClick={editableSchedule ? () => toggleService(svc.id) : undefined}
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
                                            disabled={!editableSchedule}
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
                                            disabled={!editableSchedule}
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
                                            disabled={!editableSchedule}
                                            label={copy.editor.endTime}
                                            value={field.value}
                                            onChange={field.onChange}
                                            onBlur={field.onBlur}
                                            inputRef={field.ref}
                                            name={field.name}
                                            clearable
                                            error={!!errors.endTime}
                                            helperText={
                                                validationText(errors.endTime?.message, language) ??
                                                (editableSchedule ? copy.editor.endTimeHint : undefined)
                                            }
                                        />
                                    )}
                                />
                            </div>

                            {appointment && originalEnd && originalEnd.date !== watchedDate && (
                                <Typography variant="body2">
                                    {formatLocalRange(appointment.localStart, appointment.localServiceEnd, language)}
                                </Typography>
                            )}
                            {choosingEmployee ? (
                                <>
                                    <EmployeeOptions
                                        loading={checkLoading}
                                        result={checkResult}
                                        error={checkError}
                                        selectedEmployeeId={watchedEmployee}
                                        onSelectEmployee={id => {
                                            setValue('employeeId', id)
                                            setValue('confirm', false)
                                        }}
                                        allowUnassigned={creating}
                                        retry={retryCheck}
                                        busy={busy}
                                    />
                                    {!!checkResult?.eligibleEmployees.length && watchedEmployee && !eligible && (
                                        <Alert severity="warning">{copy.editor.chooseEmployee}</Alert>
                                    )}
                                </>
                            ) : scheduleChanged ? (
                                canRunCheck && (
                                    <div className="appointment-editor__availability">
                                        {checkLoading && (
                                            <Typography role="status">{copy.editor.checkingAvailability}</Typography>
                                        )}
                                        {checkError && (
                                            <Alert
                                                severity="warning"
                                                action={<Button onClick={retryCheck}>{copy.actions.refresh}</Button>}
                                            >
                                                {checkError}
                                            </Alert>
                                        )}
                                        {checkResult &&
                                            (!hasPlace ? (
                                                <Alert severity="warning">
                                                    {appointment?.employeeId
                                                        ? copy.editor.assignedUnavailable
                                                        : copy.editor.noUnassignedPlace}
                                                </Alert>
                                            ) : (
                                                <>
                                                    <Typography variant="body2">
                                                        {appointment?.employeeName ?? copy.table.unassigned}
                                                    </Typography>
                                                    {canAssign && (
                                                        <Typography variant="caption" color="text.secondary">
                                                            {copy.editor.saveScheduleFirst}
                                                        </Typography>
                                                    )}
                                                </>
                                            ))}
                                    </div>
                                )
                            ) : (
                                appointment && (
                                    <InputField
                                        label={copy.editor.employee}
                                        value={
                                            appointment.employeeName
                                                ? `${appointment.employeeName} (${appointment.employeeCode})`
                                                : copy.table.unassigned
                                        }
                                        slotProps={{ input: { readOnly: true } }}
                                    />
                                )
                            )}
                            {showConfirmOption && eligible && (
                                <Controller
                                    control={control}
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

                            <Controller
                                control={control}
                                name="notes"
                                render={({ field }) => (
                                    <InputField
                                        {...field}
                                        label={copy.editor.notes}
                                        slotProps={{ input: { readOnly: !creating } }}
                                        multiline
                                        minRows={2}
                                        error={!!errors.notes}
                                        helperText={validationText(errors.notes?.message, language)}
                                    />
                                )}
                            />
                        </form>
                    )}
                    {appointment && section !== 'details' && (
                        <div>
                            <Typography variant="subtitle2">
                                {appointment.customerName} (#{appointment.customerCode})
                            </Typography>
                            <Typography variant="body2" color="text.secondary">
                                {formatLocalRange(appointment.localStart, appointment.localServiceEnd, language)}
                            </Typography>
                        </div>
                    )}
                    {section === 'cancel' && canCancel && (
                        <form className="appointment-editor__section" onSubmit={handleCancel} noValidate>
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
                        </form>
                    )}
                    {appointment && section === 'history' && (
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
                                                {entry.previousStartAt &&
                                                entry.newStartAt &&
                                                entry.previousStartAt !== entry.newStartAt
                                                    ? `${formatBranchInstant(entry.previousStartAt, tz, language)} → ${formatBranchInstant(entry.newStartAt, tz, language)}`
                                                    : entry.previousStatus && entry.previousStatus !== entry.newStatus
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
    const { open, target } = props
    if (!open || !target) return null
    const key =
        target.mode === 'view'
            ? target.appointmentId
            : `create-${target.initialDate ?? ''}-${target.initialStartTime ?? ''}`
    return <AppointmentForm key={key} {...props} target={target} />
}
