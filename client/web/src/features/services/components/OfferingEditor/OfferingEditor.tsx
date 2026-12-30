import { Controller, useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { Checkbox, FormControlLabel, Stack, Switch } from '@mui/material'
import { InputField } from '@/components/InputField/InputField'
import GroupsOutlined from '@mui/icons-material/GroupsOutlined'
import './OfferingEditor.scss'
import { useLanguage } from '@/hooks/useLanguage'
import { servicesMessages } from '@/locales/services'
import { offeringEdit, searchSchema } from '@/features/services/schemas/service'
import { saveOffering, type ServiceRow } from '@/api/services'
import type { EditorProps } from '@/features/services/components/ServiceEditor/ServiceEditor'
import type { Employee } from '@/api/employees'

type Props = EditorProps & { branch: string; row: ServiceRow; employees: readonly Employee[] | null; buffer: number }

export function OfferingEditor({ org, formId, submit, branch, row, employees, buffer }: Props) {
    const t = servicesMessages[useLanguage().language]
    const filter = useForm({ resolver: zodResolver(searchSchema), defaultValues: { search: '' } })
    const query = useWatch({ control: filter.control, name: 'search' }).trim().toLowerCase()
    const visible = employees?.filter(e => (e.fullName + ' ' + e.code).toLowerCase().includes(query))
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
                        className="offering-toggle"
                        labelPlacement="start"
                        label={t.enabled}
                        control={<Switch checked={field.value} onChange={field.onChange} />}
                    />
                )}
            />
            <div className="offering-times">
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
            </div>
            {visible && (
                <Controller
                    name="employeeIds"
                    control={control}
                    render={({ field, fieldState }) => {
                        const selected = field.value ?? []
                        return (
                            <section className="offering-staff" aria-label={t.staff}>
                                <h3>
                                    <GroupsOutlined />
                                    {t.staff}
                                    <span>{t.selected(selected.length)}</span>
                                </h3>
                                <p>{t.staffHint}</p>
                                <Controller
                                    control={filter.control}
                                    name="search"
                                    render={({ field: search }) => (
                                        <InputField
                                            label={t.search}
                                            value={search.value}
                                            onChange={search.onChange}
                                            inputRef={search.ref}
                                        />
                                    )}
                                />
                                <div className="offering-staff__list">
                                    {visible.length === 0 && <p>{t.noStaff}</p>}
                                    {visible.map(e => {
                                        const checked = selected.includes(e.id)
                                        return (
                                            <label key={e.id}>
                                                <Checkbox
                                                    size="small"
                                                    checked={checked}
                                                    onChange={(_, on) =>
                                                        field.onChange(
                                                            on
                                                                ? [...selected, e.id]
                                                                : selected.filter(id => id !== e.id)
                                                        )
                                                    }
                                                />
                                                <strong>{e.fullName}</strong>
                                                <small>{e.code}</small>
                                            </label>
                                        )
                                    })}
                                </div>
                                {fieldState.invalid && <p role="alert">{t.invalid}</p>}
                            </section>
                        )
                    }}
                />
            )}
        </Stack>
    )
}
