import { useId, type ReactNode } from 'react'
import { FormLabel, TextField, type OutlinedTextFieldProps } from '@mui/material'
import '@/assets/scss/FormFields.scss'

type Props = Omit<OutlinedTextFieldProps, 'label' | 'variant'> & { label: ReactNode }

export function InputField({ id, label, className, size = 'small', fullWidth = true, ...props }: Props) {
    const generatedId = useId()
    const inputId = id ?? generatedId
    return (
        <div className={className ? 'shared-field ' + className : 'shared-field'}>
            <FormLabel htmlFor={inputId} error={props.error} disabled={props.disabled} required={props.required}>
                {label}
            </FormLabel>
            <TextField {...props} id={inputId} variant="outlined" size={size} fullWidth={fullWidth} />
        </div>
    )
}
