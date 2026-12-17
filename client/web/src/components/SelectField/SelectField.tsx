import { useId, type Ref } from 'react'
import { FormControl, FormHelperText, FormLabel, MenuItem, Select } from '@mui/material'
import ExpandMoreRounded from '@mui/icons-material/ExpandMoreRounded'
import '@/assets/scss/FormFields.scss'

export type SelectOption = { id: string; name: string; disabled?: boolean }

type Props = {
    label: string
    options: readonly SelectOption[]
    placeholder?: string
    value: string
    onChange: (value: string) => void
    onBlur?: () => void
    inputRef?: Ref<unknown>
    name?: string
    helperText?: string
    error?: boolean
    disabled?: boolean
    allowEmpty?: boolean
    compact?: boolean
}

export function SelectField(props: Props) {
    const { label, options, placeholder, value, compact, allowEmpty } = props
    const { onChange, onBlur, inputRef, name, helperText, error, disabled } = props
    const id = useId()
    const labelId = compact ? undefined : id + '-label'
    const hintId = helperText ? id + '-hint' : undefined
    const className = compact ? 'shared-field shared-field--compact' : 'shared-field'
    const selected = options.find(option => option.id === value)
    return (
        <FormControl size="small" error={error} disabled={disabled} className={className} fullWidth={!compact}>
            {!compact && (
                <FormLabel id={labelId} htmlFor={id}>
                    {label}
                </FormLabel>
            )}
            <Select<string>
                id={id}
                labelId={labelId}
                displayEmpty
                name={name}
                inputRef={inputRef}
                onBlur={onBlur}
                value={selected?.id ?? ''}
                onChange={event => onChange(event.target.value)}
                inputProps={{ 'aria-label': compact ? label : undefined, 'aria-describedby': hintId }}
                SelectDisplayProps={{ 'aria-labelledby': labelId }}
                IconComponent={ExpandMoreRounded}
                renderValue={() => selected?.name ?? placeholder}
                MenuProps={{ slotProps: { paper: { className: 'shared-field-menu' } } }}
            >
                {placeholder && (
                    <MenuItem value="" disabled={!allowEmpty}>
                        {placeholder}
                    </MenuItem>
                )}
                {options.map(option => (
                    <MenuItem key={option.id} value={option.id} disabled={option.disabled}>
                        {option.name}
                    </MenuItem>
                ))}
            </Select>
            {helperText && <FormHelperText id={hintId}>{helperText}</FormHelperText>}
        </FormControl>
    )
}
