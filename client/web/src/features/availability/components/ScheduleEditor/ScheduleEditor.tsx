import { useId } from 'react'
import { Controller, FormProvider, useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { Alert, Button, Checkbox, FormControlLabel, Stack, Switch, Typography } from '@mui/material'
import type { DateEdit, ScheduleRow } from '@/api/availability'
import { saveSchedule } from '@/api/availability'
import { DateField } from '@/components/DateField/DateField'
import { Modal } from '@/components/Modal/Modal'
import { SelectField } from '@/components/SelectField/SelectField'
import { WriteError } from '@/features/administration/components/AdminState/AdminState'
import type { AdminProps } from '@/features/administration/types/AdminProps'
import { PeriodEditor } from '@/features/availability/components/PeriodEditor/PeriodEditor'
import { scheduleFormForWeek, clock, toMinutes, weekdays, dayAt } from '@/features/availability/schemas/schedule'
import { useAdminWrite } from '@/hooks/useAdminWrite'
import { useLanguage } from '@/hooks/useLanguage'
import { availabilityMessages } from '@/locales/availability'
import './ScheduleEditor.scss'

export type EditTarget = { row: ScheduleRow; weekday?: number; exception?: DateEdit }
type Props = AdminProps & {
    branchId: string
    target: EditTarget
    week: string
    names: string[]
    rows: ScheduleRow[]
    version: number
    close: () => void
    reload: () => void
}

export function ScheduleEditor(props: Props) {
    const { row, weekday, exception } = props.target
    const weekly = weekday !== undefined
    const t = availabilityMessages[useLanguage().language]
    const write = useAdminWrite(props)
    const formId = useId()
    const initial = weekly ? row.week.find(w => w.weekday === weekday)?.periods : exception?.periods
    const weekEnd = dayAt(props.week, 6)
    const form = useForm({
        resolver: zodResolver(scheduleFormForWeek(props.week, weekEnd)),
        defaultValues: {
            employee: row.employeeId,
            days: weekly ? [weekday] : [],
            date: weekly ? null : (exception?.day ?? props.week),
            off: weekly ? false : (exception?.dayOff ?? true),
            periods: (initial ?? []).map(p => ({ start: clock(p.start), end: clock(p.end) })),
        },
    })
    const {
        control,
        handleSubmit,
        setValue,
        formState: { errors },
    } = form
    const off = useWatch({ control, name: 'off' })
    const submit = handleSubmit(value => {
        const periods = value.periods.map(p => ({ start: toMinutes(p.start), end: toMinutes(p.end) }))
        return write.run(
            () =>
                saveSchedule(props.organizationId, props.branchId, value.employee, {
                    expectedVersion: props.version,
                    week: value.days.map(day => ({ weekday: day, periods })),
                    exception: value.date ? { day: value.date, dayOff: value.off, remove: false, periods } : null,
                }),
            props.reload
        )
    })
    return (
        <Modal
            open
            className="schedule-editor"
            title={weekly ? row.name : exception ? t.edit : t.newDate}
            busy={write.pending}
            closeLabel={t.close}
            onClose={props.close}
            actions={
                <>
                    <Button onClick={props.close} disabled={write.pending}>
                        {t.cancel}
                    </Button>
                    <Button
                        variant="contained"
                        form={formId}
                        type="submit"
                        disabled={write.pending || write.reloadRequired}
                    >
                        {t.save}
                    </Button>
                </>
            }
        >
            <FormProvider {...form}>
                <Stack component="form" id={formId} onSubmit={submit} spacing={2.5}>
                    <WriteError code={write.error} reload={!!write.reloadRequired} onReload={props.reload} />
                    {weekly ? (
                        <Stack spacing={1}>
                            <Typography variant="subtitle2">{t.copy}</Typography>
                            <Controller
                                name="days"
                                control={control}
                                render={({ field }) => (
                                    <div className="schedule-days">
                                        {weekdays.map((day, i) => (
                                            <FormControlLabel
                                                key={day}
                                                label={props.names[i]}
                                                className={[
                                                    'schedule-days__chip',
                                                    field.value.includes(day) && 'is-checked',
                                                    day === weekday && 'is-current',
                                                ]
                                                    .filter(Boolean)
                                                    .join(' ')}
                                                control={
                                                    <Checkbox
                                                        disableRipple
                                                        disabled={day === weekday}
                                                        checked={field.value.includes(day)}
                                                        onChange={(_, checked) =>
                                                            field.onChange(
                                                                checked
                                                                    ? [...field.value, day]
                                                                    : field.value.filter(d => d !== day)
                                                            )
                                                        }
                                                    />
                                                }
                                            />
                                        ))}
                                    </div>
                                )}
                            />
                            <Typography variant="caption" color="text.secondary">
                                {t.copyHint}
                            </Typography>
                        </Stack>
                    ) : (
                        <>
                            <Controller
                                name="employee"
                                control={control}
                                render={({ field }) => (
                                    <SelectField
                                        label={t.person}
                                        disabled={!!exception}
                                        options={props.rows.map(r => ({ id: r.employeeId, name: r.name }))}
                                        value={field.value}
                                        onChange={field.onChange}
                                    />
                                )}
                            />
                            <Controller
                                name="date"
                                control={control}
                                render={({ field }) => (
                                    <DateField
                                        label={t.date}
                                        min={props.week}
                                        max={weekEnd}
                                        error={!!errors.date}
                                        helperText={errors.date && t.dateInWeek(props.week, weekEnd)}
                                        inputRef={field.ref}
                                        onBlur={field.onBlur}
                                        readOnly={!!exception}
                                        value={field.value ?? ''}
                                        onChange={field.onChange}
                                    />
                                )}
                            />
                            <Controller
                                name="off"
                                control={control}
                                render={({ field }) => (
                                    <FormControlLabel
                                        label={t.off}
                                        control={
                                            <Switch
                                                checked={field.value}
                                                onChange={(_, checked) => {
                                                    field.onChange(checked)
                                                    if (checked) setValue('periods', [])
                                                }}
                                            />
                                        }
                                    />
                                )}
                            />
                        </>
                    )}
                    {!off && <PeriodEditor />}
                    {Object.keys(errors).some(key => key !== 'date') && <Alert severity="error">{t.invalid}</Alert>}
                </Stack>
            </FormProvider>
        </Modal>
    )
}
