import { Controller, useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { Checkbox, FormControlLabel, Stack } from '@mui/material'
import { InputField } from '@/components/InputField/InputField'
import { SearchSelectField } from '@/components/SearchSelectField/SearchSelectField'
import { useLanguage } from '@/hooks/useLanguage'
import { servicesMessages } from '@/locales/services'
import { offeringEdit } from '@/features/services/schemas/service'
import { saveOffering, type ServiceRow } from '@/api/services'
import type { EditorProps } from '@/features/services/components/ServiceEditor/ServiceEditor'
import type { SelectOption } from '@/components/SelectField/SelectField'

type Props = EditorProps & { branch: string; row: ServiceRow; employees: SelectOption[] | null; buffer: number }

export function OfferingEditor({ org, formId, submit, branch, row, employees, buffer }: Props) {
    const t = servicesMessages[useLanguage().language]
    const item = row.offering
    const { control, handleSubmit } = useForm({
        resolver: zodResolver(offeringEdit),
        defaultValues: {
            enabled: item?.enabled ?? false,
            durationMinutes: item?.durationMinutes ?? null,
            bufferMinutes: item?.bufferMinutes ?? null,
            employeeIds: employees ? (item?.employeeIds ?? []).filter(id => employees.some(e => e.id === id)) : null,
            expectedVersion: item?.expectedVersion ?? 0,
        },
    })
    return (
        <Stack
            spacing={2}
            component="form"
            id={formId}
            onSubmit={handleSubmit(value => submit(() => saveOffering(org, row.id, branch, value)))}
        >
            <Controller
                name="enabled"
                control={control}
                render={({ field }) => (
                    <FormControlLabel
                        label={t.enabled}
                        control={<Checkbox checked={field.value} onChange={field.onChange} />}
                    />
                )}
            />
            {(['durationMinutes', 'bufferMinutes'] as const).map(key => (
                <Controller
                    key={key}
                    name={key}
                    control={control}
                    render={({ field, fieldState }) => {
                        const duration = key === 'durationMinutes'
                        const inherited = duration ? row.defaultMinutes : buffer
                        return (
                            <InputField
                                type="number"
                                label={duration ? t.duration : t.buffer}
                                value={field.value ?? ''}
                                inputRef={field.ref}
                                onChange={event =>
                                    field.onChange(event.target.value === '' ? null : Number(event.target.value))
                                }
                                error={fieldState.invalid}
                                helperText={
                                    fieldState.invalid
                                        ? t.invalid
                                        : t.inherit +
                                          ' · ' +
                                          (inherited == null ? t.unknown : inherited + ' ' + t.minutes)
                                }
                            />
                        )
                    }}
                />
            ))}
            {employees && (
                <Controller
                    name="employeeIds"
                    control={control}
                    render={({ field, fieldState }) => (
                        <SearchSelectField
                            multiple
                            label={t.staff}
                            options={employees}
                            value={field.value ?? []}
                            inputRef={field.ref}
                            onChange={field.onChange}
                            error={fieldState.invalid}
                        />
                    )}
                />
            )}
        </Stack>
    )
}
