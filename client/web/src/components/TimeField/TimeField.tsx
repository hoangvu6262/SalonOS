import { useMemo, useState, type ReactNode, type Ref } from 'react'
import { ClickAwayListener, IconButton, InputAdornment, Paper, Popper, Typography } from '@mui/material'
import AccessTimeRounded from '@mui/icons-material/AccessTimeRounded'
import CloseRounded from '@mui/icons-material/CloseRounded'
import { InputField } from '@/components/InputField/InputField'
import { useLanguage } from '@/hooks/useLanguage'
import './TimeField.scss'

const timePattern = /^([01]\d|2[0-3]):([0-5]\d)$/
const hours = Array.from({ length: 24 }, (_, i) => String(i).padStart(2, '0'))
const minutes = Array.from({ length: 12 }, (_, i) => String(i * 5).padStart(2, '0'))

const labels = {
    en: { hour: 'Hour', minute: 'Min', pick: 'Choose time', clear: 'Clear time' },
    vi: { hour: 'Giờ', minute: 'Phút', pick: 'Chọn giờ', clear: 'Xóa giờ' },
} as const

type Props = {
    label: ReactNode
    value: string
    onChange: (value: string) => void
    onBlur?: () => void
    inputRef?: Ref<HTMLInputElement>
    name?: string
    disabled?: boolean
    required?: boolean
    error?: boolean
    helperText?: ReactNode
    placeholder?: string
    clearable?: boolean
    className?: string
}

export function TimeField({
    label,
    value,
    onChange,
    onBlur,
    inputRef,
    name,
    disabled,
    required,
    error,
    helperText,
    placeholder = 'HH:MM',
    clearable = false,
    className,
}: Props) {
    const { language } = useLanguage()
    const copy = labels[language]
    const [anchorEl, setAnchorEl] = useState<HTMLDivElement | null>(null)
    const [open, setOpen] = useState(false)

    const parsed = useMemo(() => {
        const match = timePattern.exec(value)
        return match ? { hour: match[1], minute: match[2] } : { hour: '09', minute: '00' }
    }, [value])

    function selectHour(hour: string) {
        onChange(`${hour}:${parsed.minute}`)
    }

    function selectMinute(minute: string) {
        onChange(`${parsed.hour}:${minute}`)
        setOpen(false)
    }

    return (
        <div ref={setAnchorEl} className={className ? `time-field ${className}` : 'time-field'}>
            <InputField
                label={label}
                name={name}
                inputRef={inputRef}
                value={value}
                placeholder={placeholder}
                disabled={disabled}
                required={required}
                error={error}
                helperText={helperText}
                onBlur={onBlur}
                onFocus={() => {
                    if (!disabled) setOpen(true)
                }}
                onChange={event => onChange(event.target.value)}
                slotProps={{
                    htmlInput: { maxLength: 5, inputMode: 'numeric' },
                    input: {
                        endAdornment: (
                            <InputAdornment position="end">
                                {clearable && value && !disabled && (
                                    <IconButton
                                        size="small"
                                        aria-label={copy.clear}
                                        onClick={event => {
                                            event.stopPropagation()
                                            onChange('')
                                        }}
                                        edge="end"
                                    >
                                        <CloseRounded fontSize="small" />
                                    </IconButton>
                                )}
                                <IconButton
                                    size="small"
                                    aria-label={copy.pick}
                                    disabled={disabled}
                                    onClick={() => setOpen(prev => !prev)}
                                    edge="end"
                                >
                                    <AccessTimeRounded fontSize="small" />
                                </IconButton>
                            </InputAdornment>
                        ),
                    },
                }}
            />

            <Popper
                open={open && !disabled && !!anchorEl}
                anchorEl={anchorEl}
                placement="bottom-start"
                className="time-field__popper"
                modifiers={[{ name: 'offset', options: { offset: [0, 6] } }]}
            >
                <ClickAwayListener onClickAway={() => setOpen(false)}>
                    <Paper variant="outlined" className="time-field__popover">
                        <div className="time-field__columns">
                            <div className="time-field__column">
                                <Typography variant="caption" className="time-field__col-title">
                                    {copy.hour}
                                </Typography>
                                <div className="time-field__list">
                                    {hours.map(hour => {
                                        const active = value !== '' && parsed.hour === hour
                                        return (
                                            <button
                                                key={hour}
                                                type="button"
                                                className={
                                                    active
                                                        ? 'time-field__option time-field__option--selected'
                                                        : 'time-field__option'
                                                }
                                                onClick={() => selectHour(hour)}
                                            >
                                                {hour}
                                            </button>
                                        )
                                    })}
                                </div>
                            </div>

                            <div className="time-field__column">
                                <Typography variant="caption" className="time-field__col-title">
                                    {copy.minute}
                                </Typography>
                                <div className="time-field__list">
                                    {minutes.map(minute => {
                                        const active = value !== '' && parsed.minute === minute
                                        return (
                                            <button
                                                key={minute}
                                                type="button"
                                                className={
                                                    active
                                                        ? 'time-field__option time-field__option--selected'
                                                        : 'time-field__option'
                                                }
                                                onClick={() => selectMinute(minute)}
                                            >
                                                {minute}
                                            </button>
                                        )
                                    })}
                                </div>
                            </div>
                        </div>
                    </Paper>
                </ClickAwayListener>
            </Popper>
        </div>
    )
}
