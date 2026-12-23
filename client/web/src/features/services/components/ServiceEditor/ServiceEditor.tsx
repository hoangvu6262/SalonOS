import { Controller, useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { Checkbox, FormControlLabel, Stack } from '@mui/material'
import { InputField } from '@/components/InputField/InputField'
import { useLanguage } from '@/hooks/useLanguage'
import { servicesMessages } from '@/locales/services'
import { serviceEdit } from '@/features/services/schemas/service'
import { saveService, type ServiceRow } from '@/api/services'

export type EditorProps = { org: string; formId: string; submit: (save: () => Promise<unknown>) => void }

export function ServiceEditor({ org, formId, submit, row }: EditorProps & { row?: ServiceRow }) {
    const t = servicesMessages[useLanguage().language]
    const { control, handleSubmit } = useForm({
        resolver: zodResolver(serviceEdit),
        defaultValues: {
            code: row?.code ?? '',
            name: row?.name ?? '',
            defaultMinutes: row?.defaultMinutes ?? null,
            isActive: row?.isActive ?? true,
            expectedVersion: row?.version ?? 0,
        },
    })
    return (
        <Stack
            spacing={2}
            component="form"
            id={formId}
            onSubmit={handleSubmit(value => submit(() => saveService(org, row?.id ?? null, value)))}
        >
            {(['code', 'name'] as const).map(key => (
                <Controller
                    key={key}
                    name={key}
                    control={control}
                    render={({ field, fieldState }) => (
                        <InputField
                            label={t[key]}
                            value={field.value}
                            onChange={field.onChange}
                            inputRef={field.ref}
                            error={fieldState.invalid}
                            helperText={fieldState.invalid && t.invalid}
                        />
                    )}
                />
            ))}
            <Controller
                name="defaultMinutes"
                control={control}
                render={({ field, fieldState }) => (
                    <InputField
                        label={t.duration}
                        type="number"
                        value={field.value ?? ''}
                        inputRef={field.ref}
                        onChange={event =>
                            field.onChange(event.target.value === '' ? null : Number(event.target.value))
                        }
                        error={fieldState.invalid}
                        helperText={fieldState.invalid && t.invalid}
                    />
                )}
            />
            <Controller
                name="isActive"
                control={control}
                render={({ field }) => (
                    <FormControlLabel
                        label={t.active}
                        control={<Checkbox checked={field.value} onChange={field.onChange} />}
                    />
                )}
            />
        </Stack>
    )
}
