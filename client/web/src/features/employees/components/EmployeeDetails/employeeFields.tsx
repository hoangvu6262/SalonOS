import { Controller, type FieldValues, type Path, type UseFormReturn } from 'react-hook-form'
import { DateField } from '@/components/DateField/DateField'
import { InputField } from '@/components/InputField/InputField'
import type { useEmployeeCopy } from '@/hooks/useEmployeeCopy'

export function feedback<T extends FieldValues>(
    t: ReturnType<typeof useEmployeeCopy>['t'],
    form: UseFormReturn<T>,
    name: Path<T>
) {
    const message = form.getFieldState(name, form.formState).error?.message
    if (
        message === 'required' ||
        message === 'invalidDate' ||
        message === 'emailInvalid' ||
        message === 'tooLong' ||
        message === 'amountInvalid'
    )
        return t(message)
}

export function field<T extends FieldValues>(
    form: UseFormReturn<T>,
    name: Path<T>,
    label: string,
    helperText?: string,
    type = 'text',
    disabled = false,
    currency?: string
) {
    if (type === 'date') {
        return (
            <Controller
                control={form.control}
                name={name}
                render={({ field: dateField }) => (
                    <DateField
                        label={label}
                        value={dateField.value ?? ''}
                        onChange={dateField.onChange}
                        onBlur={dateField.onBlur}
                        inputRef={dateField.ref}
                        disabled={disabled}
                        error={!!helperText}
                        helperText={helperText}
                    />
                )}
            />
        )
    }
    const { ref, ...input } = form.register(name)
    return (
        <InputField
            {...input}
            currency={currency}
            inputRef={ref}
            label={label}
            type={type}
            disabled={disabled}
            error={!!helperText}
            helperText={helperText}
        />
    )
}
