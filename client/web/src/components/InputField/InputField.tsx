import { useId, type ReactNode } from 'react'
import { currencyLabel } from '@/utils/currency'
import { InputAdornment, FormLabel, TextField, type OutlinedTextFieldProps } from '@mui/material'
import '@/assets/scss/FormFields.scss'

type Props = Omit<OutlinedTextFieldProps, 'label' | 'variant'> & { label: ReactNode; currency?: string }

export function InputField({ id, label, currency, className, size = 'small', fullWidth = true, ...props }: Props) {
    const generatedId = useId()
    const inputId = id ?? generatedId
    const unit = currencyLabel(currency)
    return (
        <div className={className ? 'shared-field ' + className : 'shared-field'}>
            <FormLabel htmlFor={inputId} error={props.error} disabled={props.disabled} required={props.required}>
                {label}
            </FormLabel>
            <TextField
                autoComplete="off"
                {...props}
                slotProps={
                    unit
                        ? {
                              ...props.slotProps,
                              input: { endAdornment: <InputAdornment position="end">{unit}</InputAdornment> },
                          }
                        : props.slotProps
                }
                id={inputId}
                variant="outlined"
                size={size}
                fullWidth={fullWidth}
            />
        </div>
    )
}
