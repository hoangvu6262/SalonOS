import { useId } from 'react'
import { Controller, FormProvider, useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { Alert, Button, Checkbox, FormControlLabel, Stack, Typography } from '@mui/material'
import type { DateEdit, ScheduleRow } from '@/api/availability'
import { saveSchedule } from '@/api/availability'
import { InputField } from '@/components/InputField/InputField'
import { Modal } from '@/components/Modal/Modal'
import { SelectField } from '@/components/SelectField/SelectField'
import { WriteError } from '@/features/administration/components/AdminState/AdminState'
import type { AdminProps } from '@/features/administration/types/AdminProps'
import { PeriodEditor } from '@/features/availability/components/PeriodEditor/PeriodEditor'
import { scheduleForm, clock, toMinutes, weekdays, dayAt } from '@/features/availability/schemas/schedule'
import { useAdminWrite } from '@/hooks/useAdminWrite'
import { useLanguage } from '@/hooks/useLanguage'
import { availabilityMessages } from '@/locales/availability'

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
    const form = useForm({
        resolver: zodResolver(scheduleForm),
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
            size="wide"
            title={weekly ? row.name : exception ? t.edit : t.newDate}
            busy={write.pending}
            closeLabel={t.close}
            onClose={props.close}
            actions={
                <Button
                    variant="contained"
                    form={formId}
                    type="submit"
                    disabled={write.pending || write.reloadRequired}
                >
                    {t.save}
                </Button>
            }
        >
            <FormProvider {...form}>
                <Stack component="form" id={formId} onSubmit={submit} spacing={2}>
                    <WriteError code={write.error} reload={!!write.reloadRequired} onReload={props.reload} />
                    {weekly ? (
                        <>
                            <Typography variant="subtitle2">{t.copy}</Typography>
                            <Controller
                                name="days"
                                control={control}
                                render={({ field }) => (
                                    <Stack direction="row" flexWrap="wrap">
                                        {weekdays.map((day, i) => (
                                            <FormControlLabel
                                                key={day}
                                                label={props.names[i]}
                                                control={
                                                    <Checkbox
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
                                    </Stack>
                                )}
                            />
                        </>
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
                                    <InputField
                                        label={t.date}
                                        type="date"
                                        slotProps={{
                                            htmlInput: {
                                                min: props.week,
                                                max: dayAt(props.week, 6),
                                                readOnly: !!exception,
                                            },
                                        }}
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
                                            <Checkbox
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
                    {Object.keys(errors).length > 0 && <Alert severity="error">{t.invalid}</Alert>}
                </Stack>
            </FormProvider>
        </Modal>
    )
}
