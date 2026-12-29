import { Controller, useFieldArray, useFormContext, useWatch } from 'react-hook-form'
import type { z } from 'zod'
import { Autocomplete, Button, IconButton, Stack, Tooltip, Typography } from '@mui/material'
import AddRounded from '@mui/icons-material/AddRounded'
import DeleteOutlineRounded from '@mui/icons-material/DeleteOutlineRounded'
import ExpandMoreRounded from '@mui/icons-material/ExpandMoreRounded'
import { InputField } from '@/components/InputField/InputField'
import { useLanguage } from '@/hooks/useLanguage'
import { availabilityMessages } from '@/locales/availability'
import {
    endTimeOptions,
    isClockTime,
    startTimeOptions,
    type scheduleForm,
} from '@/features/availability/schemas/schedule'
import './PeriodEditor.scss'

const rowMessages = { overlap: 'overlap', order: 'order' } as const

function filterTimes(options: string[], { inputValue }: { inputValue: string }) {
    const query = inputValue.trim()
    if (!query || options.includes(query)) return options
    return options.filter(option => option.includes(query))
}

export function PeriodEditor() {
    const {
        control,
        formState: { errors },
    } = useFormContext<z.infer<typeof scheduleForm>>()
    const { fields, append, remove } = useFieldArray({ control, name: 'periods' })
    const periods = useWatch({ control, name: 'periods' })
    const t = availabilityMessages[useLanguage().language]
    return (
        <Stack spacing={1.5} className="schedule-periods">
            <Typography variant="subtitle2">{t.hours}</Typography>
            {!fields.length && (
                <Typography variant="body2" color="text.secondary" className="schedule-periods__empty">
                    {t.noPeriods}
                </Typography>
            )}
            {fields.map((row, i) => {
                const rowError = errors.periods?.[i]
                const startValue = periods?.[i]?.start ?? ''
                const message =
                    rowError?.start?.message === rowMessages.overlap
                        ? t.overlap
                        : rowError?.end?.message === rowMessages.order
                          ? t.order
                          : undefined
                return (
                    <div key={row.id} className="schedule-periods__item">
                        <div className="schedule-periods__row">
                            {(['start', 'end'] as const).map(key => (
                                <Controller
                                    key={key}
                                    control={control}
                                    name={`periods.${i}.${key}`}
                                    render={({ field, fieldState }) => (
                                        <Autocomplete<string, false, true, true>
                                            freeSolo
                                            disableClearable
                                            forcePopupIcon
                                            openOnFocus
                                            autoHighlight
                                            size="small"
                                            fullWidth
                                            options={key === 'start' ? startTimeOptions : endTimeOptions}
                                            filterOptions={filterTimes}
                                            getOptionDisabled={option =>
                                                key === 'end' && isClockTime(startValue) && option <= startValue
                                            }
                                            popupIcon={<ExpandMoreRounded fontSize="small" />}
                                            value={field.value}
                                            inputValue={field.value}
                                            onBlur={field.onBlur}
                                            onInputChange={(_, next) => field.onChange(next)}
                                            onChange={(_, next) => field.onChange(next)}
                                            slotProps={{
                                                paper: { className: 'shared-field-menu' },
                                                listbox: { className: 'schedule-periods__time-list' },
                                            }}
                                            renderInput={params => (
                                                <InputField
                                                    {...params}
                                                    label={t[key]}
                                                    inputRef={field.ref}
                                                    placeholder={t.format}
                                                    error={fieldState.invalid}
                                                />
                                            )}
                                        />
                                    )}
                                />
                            ))}
                            <Tooltip title={t.remove}>
                                <IconButton
                                    className="schedule-periods__remove"
                                    aria-label={t.remove}
                                    onClick={() => remove(i)}
                                >
                                    <DeleteOutlineRounded fontSize="small" />
                                </IconButton>
                            </Tooltip>
                        </div>
                        {message && (
                            <Typography variant="caption" color="error">
                                {message}
                            </Typography>
                        )}
                    </div>
                )
            })}
            <Typography variant="caption" color="text.secondary">
                {t.midnight}
            </Typography>
            <Button
                className="schedule-periods__add"
                startIcon={<AddRounded />}
                onClick={() => append({ start: '', end: '' })}
            >
                {t.add}
            </Button>
        </Stack>
    )
}
