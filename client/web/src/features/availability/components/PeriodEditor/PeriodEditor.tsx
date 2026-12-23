import { Controller, useFieldArray, useFormContext } from 'react-hook-form'
import type { z } from 'zod'
import { Button, Stack, Typography } from '@mui/material'
import { InputField } from '@/components/InputField/InputField'
import { useLanguage } from '@/hooks/useLanguage'
import { availabilityMessages } from '@/locales/availability'
import type { scheduleForm } from '@/features/availability/schemas/schedule'

export function PeriodEditor() {
    const { control } = useFormContext<z.infer<typeof scheduleForm>>()
    const { fields, append, remove } = useFieldArray({ control, name: 'periods' })
    const t = availabilityMessages[useLanguage().language]
    return (
        <Stack spacing={1}>
            <Typography variant="body2">{t.midnight}</Typography>
            {fields.map((row, i) => (
                <Stack key={row.id} direction="row" spacing={1} alignItems="center">
                    {(['start', 'end'] as const).map(key => (
                        <Controller
                            key={key}
                            control={control}
                            name={`periods.${i}.${key}`}
                            render={({ field, fieldState }) => (
                                <InputField
                                    label={t[key]}
                                    value={field.value}
                                    onChange={field.onChange}
                                    inputRef={field.ref}
                                    placeholder={t.format}
                                    error={fieldState.invalid}
                                    helperText={fieldState.error?.message === 'overlap' ? t.overlap : undefined}
                                />
                            )}
                        />
                    ))}
                    <Button color="error" onClick={() => remove(i)}>
                        {t.remove}
                    </Button>
                </Stack>
            ))}
            <Button variant="outlined" onClick={() => append({ start: '', end: '' })}>
                {t.add}
            </Button>
        </Stack>
    )
}
