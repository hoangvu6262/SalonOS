import { useMemo, useRef, useState, type ReactNode, type Ref } from 'react'
import {
    Button,
    ClickAwayListener,
    IconButton,
    InputAdornment,
    Paper,
    Popper,
    Tooltip,
    Typography,
} from '@mui/material'
import CalendarMonthRounded from '@mui/icons-material/CalendarMonthRounded'
import ChevronLeftRounded from '@mui/icons-material/ChevronLeftRounded'
import ChevronRightRounded from '@mui/icons-material/ChevronRightRounded'
import ExpandMoreRounded from '@mui/icons-material/ExpandMoreRounded'
import { InputField } from '@/components/InputField/InputField'
import { useLanguage } from '@/hooks/useLanguage'
import { dateMessages } from '@/locales/date'
import './DateField.scss'

const isoDatePattern = /^(\d{4})-(\d{2})-(\d{2})$/
const calendarCellCount = 42
const monthsPerYear = 12

type DateParts = { year: number; month: number; day: number }
type ViewMonth = { year: number; month: number }

type Props = {
    label: ReactNode
    buttonLabel?: string
    value: string
    onChange: (value: string) => void
    onBlur?: () => void
    inputRef?: Ref<HTMLInputElement>
    name?: string
    min?: string
    max?: string
    readOnly?: boolean
    disabled?: boolean
    required?: boolean
    error?: boolean
    helperText?: ReactNode
    placeholder?: string
    clearable?: boolean
    className?: string
}

function parseIsoDate(value?: string): DateParts | null {
    if (!value) return null
    const match = isoDatePattern.exec(value)
    if (!match) return null
    const year = Number(match[1])
    const month = Number(match[2]) - 1
    const day = Number(match[3])
    const check = new Date(Date.UTC(year, month, day))
    if (check.getUTCFullYear() !== year || check.getUTCMonth() !== month || check.getUTCDate() !== day) return null
    return { year, month, day }
}

function formatIsoDate(year: number, month: number, day: number) {
    return `${String(year).padStart(4, '0')}-${String(month + 1).padStart(2, '0')}-${String(day).padStart(2, '0')}`
}

function localTodayIso() {
    return new Intl.DateTimeFormat('sv-SE', { year: 'numeric', month: '2-digit', day: '2-digit' }).format(new Date())
}

function shiftMonth(view: ViewMonth, delta: number): ViewMonth {
    const total = view.year * monthsPerYear + view.month + delta
    return { year: Math.floor(total / monthsPerYear), month: ((total % monthsPerYear) + monthsPerYear) % monthsPerYear }
}

function isOutOfRange(iso: string, min?: string, max?: string) {
    return (!!min && iso < min) || (!!max && iso > max)
}

export function DateField(props: Props) {
    const { label, value, onChange, onBlur, inputRef, name, min, max, readOnly, disabled, required } = props
    const { error, helperText, placeholder, clearable, className } = props
    const { language } = useLanguage()
    const copy = dateMessages[language]
    const triggerRef = useRef<HTMLButtonElement>(null)
    const anchorRef = useRef<HTMLDivElement>(null)
    const [anchorEl, setAnchorEl] = useState<HTMLElement | null>(null)
    const open = Boolean(anchorEl)
    const [mode, setMode] = useState<'days' | 'months'>('days')
    const todayIso = localTodayIso()

    const initialView = (): ViewMonth => {
        const parsed = parseIsoDate(value) ?? parseIsoDate(min) ?? parseIsoDate(todayIso)
        return parsed ? { year: parsed.year, month: parsed.month } : { year: new Date().getUTCFullYear(), month: 0 }
    }
    const [view, setView] = useState<ViewMonth>(initialView)

    const monthLabel = useMemo(
        () =>
            new Intl.DateTimeFormat(language, { month: 'long', year: 'numeric', timeZone: 'UTC' }).format(
                new Date(Date.UTC(view.year, view.month, 1))
            ),
        [language, view.year, view.month]
    )

    const monthNames = useMemo(() => {
        const formatter = new Intl.DateTimeFormat(language, { month: 'short', timeZone: 'UTC' })
        return Array.from({ length: monthsPerYear }, (_, month) => formatter.format(new Date(Date.UTC(2026, month, 1))))
    }, [language])

    const cells = useMemo(() => {
        const firstDay = new Date(Date.UTC(view.year, view.month, 1))
        const mondayOffset = (firstDay.getUTCDay() + 6) % 7
        return Array.from({ length: calendarCellCount }, (_, index) => {
            const cellDate = new Date(Date.UTC(view.year, view.month, 1 - mondayOffset + index))
            const year = cellDate.getUTCFullYear()
            const month = cellDate.getUTCMonth()
            const day = cellDate.getUTCDate()
            const iso = formatIsoDate(year, month, day)
            return {
                iso,
                day,
                inMonth: year === view.year && month === view.month,
                disabled: isOutOfRange(iso, min, max),
                isToday: iso === todayIso,
                isSelected: iso === value,
            }
        })
    }, [view.year, view.month, min, max, todayIso, value])

    const interactive = !disabled && !readOnly
    const todayDisabled = isOutOfRange(todayIso, min, max)

    function openPicker() {
        if (!interactive) return
        setView(initialView())
        setMode('days')
        setAnchorEl(anchorRef.current)
    }

    function closePicker() {
        setAnchorEl(null)
    }

    function togglePicker() {
        if (open) {
            closePicker()
            return
        }
        openPicker()
    }

    function selectDate(iso: string) {
        if (isOutOfRange(iso, min, max)) return
        onChange(iso)
        closePicker()
        triggerRef.current?.focus()
    }

    return (
        <ClickAwayListener onClickAway={closePicker}>
            <div ref={anchorRef} className={className ? `date-field ${className}` : 'date-field'}>
                {props.buttonLabel ? (
                    <Button
                        ref={triggerRef}
                        className="date-field__trigger"
                        aria-expanded={open}
                        aria-label={typeof label === 'string' ? label + ' ' + props.buttonLabel : undefined}
                        disabled={!interactive}
                        startIcon={<CalendarMonthRounded />}
                        endIcon={<ExpandMoreRounded />}
                        onClick={togglePicker}
                        onKeyDown={event => {
                            if (event.key === 'Escape') closePicker()
                        }}
                    >
                        {props.buttonLabel}
                    </Button>
                ) : (
                    <InputField
                        label={label}
                        name={name}
                        value={value}
                        inputRef={inputRef}
                        onBlur={onBlur}
                        disabled={disabled}
                        required={required}
                        error={error}
                        helperText={helperText}
                        placeholder={placeholder ?? copy.placeholder}
                        onKeyDown={event => {
                            if (event.key === 'Escape' && open) {
                                event.stopPropagation()
                                closePicker()
                            } else if (event.key === 'ArrowDown' && !open && interactive) {
                                event.preventDefault()
                                openPicker()
                            }
                        }}
                        onChange={event => {
                            const next = event.target.value
                            onChange(next)
                            const parsed = parseIsoDate(next)
                            if (parsed) setView({ year: parsed.year, month: parsed.month })
                        }}
                        slotProps={{
                            htmlInput: { min, max, readOnly, inputMode: 'numeric' },
                            input: {
                                endAdornment: (
                                    <InputAdornment position="end">
                                        <Tooltip title={copy.openCalendar}>
                                            <span>
                                                <IconButton
                                                    size="small"
                                                    edge="end"
                                                    aria-label={copy.openCalendar}
                                                    disabled={!interactive}
                                                    onClick={event => {
                                                        event.stopPropagation()
                                                        togglePicker()
                                                    }}
                                                >
                                                    <CalendarMonthRounded fontSize="small" />
                                                </IconButton>
                                            </span>
                                        </Tooltip>
                                    </InputAdornment>
                                ),
                            },
                        }}
                    />
                )}
                <Popper open={open} anchorEl={anchorEl} placement="bottom-start" className="date-field__popper">
                    <Paper
                        className="date-field__calendar"
                        elevation={0}
                        onKeyDown={event => {
                            if (event.key === 'Escape') {
                                event.stopPropagation()
                                closePicker()
                                triggerRef.current?.focus()
                            }
                        }}
                    >
                        <div className="date-field__header">
                            <Button
                                size="small"
                                className="date-field__month-toggle"
                                aria-label={copy.chooseMonth}
                                endIcon={
                                    <ExpandMoreRounded
                                        fontSize="small"
                                        className={mode === 'months' ? 'is-open' : undefined}
                                    />
                                }
                                onClick={() => setMode(current => (current === 'days' ? 'months' : 'days'))}
                            >
                                {mode === 'days' ? monthLabel : view.year}
                            </Button>
                            <div className="date-field__nav">
                                <IconButton
                                    size="small"
                                    aria-label={mode === 'days' ? copy.previousMonth : copy.previousYear}
                                    onClick={() =>
                                        setView(current =>
                                            mode === 'days'
                                                ? shiftMonth(current, -1)
                                                : { ...current, year: current.year - 1 }
                                        )
                                    }
                                >
                                    <ChevronLeftRounded fontSize="small" />
                                </IconButton>
                                <IconButton
                                    size="small"
                                    aria-label={mode === 'days' ? copy.nextMonth : copy.nextYear}
                                    onClick={() =>
                                        setView(current =>
                                            mode === 'days'
                                                ? shiftMonth(current, 1)
                                                : { ...current, year: current.year + 1 }
                                        )
                                    }
                                >
                                    <ChevronRightRounded fontSize="small" />
                                </IconButton>
                            </div>
                        </div>

                        {mode === 'days' ? (
                            <>
                                <div className="date-field__weekdays">
                                    {copy.weekdays.map(weekday => (
                                        <Typography key={weekday} variant="caption" className="date-field__weekday">
                                            {weekday}
                                        </Typography>
                                    ))}
                                </div>
                                <div className="date-field__grid">
                                    {cells.map(cell => (
                                        <button
                                            key={cell.iso}
                                            type="button"
                                            disabled={cell.disabled}
                                            aria-label={cell.iso}
                                            autoFocus={!!props.buttonLabel && cell.isSelected}
                                            aria-pressed={cell.isSelected}
                                            className={[
                                                'date-field__day',
                                                !cell.inMonth && 'is-outside',
                                                cell.isToday && 'is-today',
                                                cell.isSelected && 'is-selected',
                                            ]
                                                .filter(Boolean)
                                                .join(' ')}
                                            onClick={() => selectDate(cell.iso)}
                                        >
                                            {cell.day}
                                        </button>
                                    ))}
                                </div>
                            </>
                        ) : (
                            <div className="date-field__months">
                                {monthNames.map((nameLabel, monthIndex) => (
                                    <button
                                        key={monthIndex}
                                        type="button"
                                        className={['date-field__month', view.month === monthIndex && 'is-selected']
                                            .filter(Boolean)
                                            .join(' ')}
                                        onClick={() => {
                                            setView(current => ({ ...current, month: monthIndex }))
                                            setMode('days')
                                        }}
                                    >
                                        {nameLabel}
                                    </button>
                                ))}
                            </div>
                        )}

                        <div className="date-field__footer">
                            {clearable ? (
                                <Button
                                    size="small"
                                    className="date-field__footer-btn"
                                    onClick={() => {
                                        onChange('')
                                        closePicker()
                                    }}
                                >
                                    {copy.clear}
                                </Button>
                            ) : (
                                <span />
                            )}
                            <Button
                                size="small"
                                className="date-field__footer-btn"
                                disabled={todayDisabled}
                                onClick={() => selectDate(todayIso)}
                            >
                                {copy.today}
                            </Button>
                        </div>
                    </Paper>
                </Popper>
            </div>
        </ClickAwayListener>
    )
}
