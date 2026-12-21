import { useMemo, type Ref } from 'react'
import { Autocomplete, createFilterOptions } from '@mui/material'
import { InputField } from '@/components/InputField/InputField'
import { useLanguage } from '@/hooks/useLanguage'
import { currencyCodes, currencyLabel, currencySymbol } from '@/utils/currency'
import './CurrencyField.scss'

type Props = {
    value: string
    onChange: (code: string) => void
    onBlur: () => void
    inputRef: Ref<HTMLInputElement>
    label: string
    helperText?: string
    disabled?: boolean
}
export function CurrencyField({ value, onChange, onBlur, inputRef, label, helperText, disabled }: Props) {
    const { language } = useLanguage()
    const names = useMemo(() => new Intl.DisplayNames([language], { type: 'currency' }), [language])
    const describe = (code: string) => currencyLabel(code) + ' · ' + names.of(code)
    return (
        <Autocomplete
            fullWidth
            size="small"
            disabled={disabled}
            freeSolo
            forcePopupIcon
            openOnFocus
            slotProps={{ listbox: { className: 'currency-options' } }}
            options={currencyCodes}
            value={disabled ? null : value || null}
            inputValue={disabled ? '' : value}
            onInputChange={(_, text, reason) => {
                if (reason === 'input' || reason === 'clear') onChange(text)
            }}
            onChange={(_, code) => onChange(code ?? '')}
            onBlur={onBlur}
            filterOptions={createFilterOptions({ stringify: describe })}
            renderOption={({ key, ...props }, code) => (
                <li key={key} {...props} aria-label={describe(code)}>
                    <strong className="currency-options__code">{code}</strong>
                    <span>{names.of(code)}</span>
                    <span className="currency-options__symbol">{currencySymbol(code)}</span>
                </li>
            )}
            renderInput={params => (
                <InputField
                    {...params}
                    inputRef={inputRef}
                    label={label}
                    error={!!helperText}
                    helperText={helperText}
                />
            )}
        />
    )
}
