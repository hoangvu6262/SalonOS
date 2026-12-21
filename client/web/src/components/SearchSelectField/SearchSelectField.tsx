import { type Ref } from 'react'
import { Autocomplete, type AutocompleteRenderInputParams } from '@mui/material'
import { InputField } from '@/components/InputField/InputField'
import type { SelectOption } from '@/components/SelectField/SelectField'
import { useLanguage } from '@/hooks/useLanguage'
import { selectMessages } from '@/locales/select'

type Props = {
    label: string
    options: readonly SelectOption[]
    loading?: boolean
    disabled?: boolean
    onBlur?: () => void
    inputRef?: Ref<HTMLInputElement>
    error?: boolean
    helperText?: string
} & (
    | { multiple?: false; value: string | null; onChange: (id: string | null) => void }
    | { multiple: true; value: string[]; onChange: (ids: string[]) => void }
)

export function SearchSelectField(props: Props) {
    const copy = selectMessages[useLanguage().language]
    const byId = new Map(props.options.map(option => [option.id, option]))
    const common = {
        ...copy,
        fullWidth: true,
        size: 'small' as const,
        disabled: props.disabled,
        loading: props.loading,
        onBlur: props.onBlur,
        options: [...byId.keys()],
        getOptionKey: (id: string) => id,
        getOptionLabel: (id: string) => byId.get(id)?.name ?? '',
        getOptionDisabled: (id: string) => !!byId.get(id)?.disabled,
        slotProps: { paper: { className: 'shared-field-menu' } },
        renderInput: (params: AutocompleteRenderInputParams) => (
            <InputField
                {...params}
                label={props.label}
                inputRef={props.inputRef}
                error={props.error}
                helperText={props.helperText}
            />
        ),
    }
    return props.multiple ? (
        <Autocomplete
            {...common}
            multiple
            disableCloseOnSelect
            value={props.value}
            onChange={(_, ids) => props.onChange(ids)}
        />
    ) : (
        <Autocomplete {...common} value={props.value} onChange={(_, id) => props.onChange(id)} />
    )
}
