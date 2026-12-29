import { useEffect, useMemo } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { Button, Checkbox, FormControlLabel, ToggleButton, ToggleButtonGroup } from '@mui/material'
import AddRounded from '@mui/icons-material/AddRounded'
import CalendarMonthOutlined from '@mui/icons-material/CalendarMonthOutlined'
import ViewListOutlined from '@mui/icons-material/ViewListOutlined'
import type { EmployeeOption } from '@/api/customers'
import { DateField } from '@/components/DateField/DateField'
import { SelectField } from '@/components/SelectField/SelectField'
import { appointmentFilterSchema, type AppointmentFilterFormValues } from '@/features/appointments/schemas/appointment'
import { validationText } from '@/features/appointments/utils/errorMessage'
import {
    UNASSIGNED_FILTER_VALUE,
    type AppointmentsFilterState,
    type AppointmentsViewMode,
} from '@/hooks/useAppointmentsWorkspace'
import { useLanguage } from '@/hooks/useLanguage'
import { appointmentMessages } from '@/locales/appointments'

type Props = {
    viewMode: AppointmentsViewMode
    onViewModeChange: (mode: AppointmentsViewMode) => void
    filters: AppointmentsFilterState
    onApplyFilters: (next: Partial<AppointmentsFilterState>) => void
    onResetFilters: () => void
    canViewBranch: boolean
    canCreate: boolean
    employees: readonly EmployeeOption[]
    onNewAppointment: () => void
}

export function AppointmentsFilterBar({
    viewMode,
    onViewModeChange,
    filters,
    onApplyFilters,
    onResetFilters,
    canViewBranch,
    canCreate,
    employees,
    onNewAppointment,
}: Props) {
    const { language } = useLanguage()
    const copy = appointmentMessages[language]

    const {
        control,
        handleSubmit,
        reset,
        formState: { errors },
    } = useForm<AppointmentFilterFormValues>({ resolver: zodResolver(appointmentFilterSchema), defaultValues: filters })

    useEffect(() => {
        reset(filters)
    }, [filters, reset])

    const employeeSelectOptions = useMemo(
        () => [
            { id: UNASSIGNED_FILTER_VALUE, name: copy.filters.unassignedOnly },
            ...employees.map(emp => ({ id: emp.id, name: emp.code ? `${emp.fullName} (${emp.code})` : emp.fullName })),
        ],
        [employees, copy.filters.unassignedOnly]
    )

    const submit = handleSubmit(values => {
        onApplyFilters(values)
    })

    return (
        <form
            className="appointments-page__toolbar"
            onSubmit={e => {
                e.preventDefault()
                void submit()
            }}
            noValidate
        >
            <div className="appointments-page__toolbar-top">
                <ToggleButtonGroup
                    exclusive
                    size="small"
                    className="appointments-page__view-switch"
                    value={viewMode}
                    onChange={(_, value: AppointmentsViewMode | null) => {
                        if (value) onViewModeChange(value)
                    }}
                    aria-label={copy.title}
                >
                    <ToggleButton value="calendar">
                        <CalendarMonthOutlined fontSize="small" />
                        <span>{copy.views.calendar}</span>
                    </ToggleButton>
                    <ToggleButton value="list">
                        <ViewListOutlined fontSize="small" />
                        <span>{copy.views.list}</span>
                    </ToggleButton>
                </ToggleButtonGroup>

                {canCreate && (
                    <Button variant="contained" startIcon={<AddRounded />} onClick={onNewAppointment}>
                        {copy.actions.newAppointment}
                    </Button>
                )}
            </div>

            <div className="appointments-page__filters">
                <Controller
                    control={control}
                    name="fromDate"
                    render={({ field }) => (
                        <DateField
                            label={copy.filters.fromDate}
                            value={field.value}
                            onChange={val => {
                                field.onChange(val)
                                void submit()
                            }}
                            onBlur={field.onBlur}
                            inputRef={field.ref}
                            name={field.name}
                            error={!!errors.fromDate}
                            helperText={validationText(errors.fromDate?.message, language)}
                        />
                    )}
                />
                <Controller
                    control={control}
                    name="toDate"
                    render={({ field }) => (
                        <DateField
                            label={copy.filters.toDate}
                            value={field.value}
                            onChange={val => {
                                field.onChange(val)
                                void submit()
                            }}
                            onBlur={field.onBlur}
                            inputRef={field.ref}
                            name={field.name}
                            error={!!errors.toDate}
                            helperText={validationText(errors.toDate?.message, language)}
                        />
                    )}
                />
                {canViewBranch && (
                    <Controller
                        control={control}
                        name="employeeFilter"
                        render={({ field }) => (
                            <SelectField
                                allowEmpty
                                label={copy.filters.employee}
                                placeholder={copy.filters.allEmployees}
                                options={employeeSelectOptions}
                                value={field.value}
                                onChange={val => {
                                    field.onChange(val)
                                    void submit()
                                }}
                                onBlur={field.onBlur}
                                inputRef={field.ref}
                                name={field.name}
                            />
                        )}
                    />
                )}
                <Controller
                    control={control}
                    name="includeCancelled"
                    render={({ field }) => (
                        <FormControlLabel
                            className="appointments-page__cancelled-toggle"
                            control={
                                <Checkbox
                                    size="small"
                                    checked={field.value}
                                    onChange={(_, checked) => {
                                        field.onChange(checked)
                                        void submit()
                                    }}
                                />
                            }
                            label={copy.filters.includeCancelled}
                        />
                    )}
                />
                <Button
                    className="appointments-page__reset-btn"
                    variant="outlined"
                    size="small"
                    onClick={onResetFilters}
                >
                    {copy.filters.reset}
                </Button>
            </div>
        </form>
    )
}
