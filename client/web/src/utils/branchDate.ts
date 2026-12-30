import type { Language } from '@/locales/languages'

const localeTag: Record<Language, string> = { en: 'en-US', vi: 'vi-VN' }

export function branchDate(timeZone: string) {
    return new Intl.DateTimeFormat('sv-SE', { year: 'numeric', month: '2-digit', day: '2-digit', timeZone }).format(
        new Date()
    )
}

export function shiftIsoDate(isoDate: string, days: number) {
    const [year, month, day] = isoDate.split('-').map(Number)
    const utc = new Date(Date.UTC(year, month - 1, day + days))
    return `${String(utc.getUTCFullYear()).padStart(4, '0')}-${String(utc.getUTCMonth() + 1).padStart(2, '0')}-${String(utc.getUTCDate()).padStart(2, '0')}`
}

export function branchWeekRange(timeZone: string) {
    const today = branchDate(timeZone)
    const [year, month, day] = today.split('-').map(Number)
    const weekday = new Date(Date.UTC(year, month - 1, day)).getUTCDay()
    const mondayOffset = weekday === 0 ? -6 : 1 - weekday
    const fromDate = shiftIsoDate(today, mondayOffset)
    const toDate = shiftIsoDate(fromDate, 6)
    return { today, fromDate, toDate }
}

export function toCalendarWallClock(localIso: string) {
    return localIso.length === 16 ? `${localIso}:00Z` : `${localIso}Z`
}

export function fromCalendarWallClock(date: Date) {
    return date.toISOString().slice(0, 16)
}

export function fromCalendarDate(date: Date) {
    return date.toISOString().slice(0, 10)
}

export function splitLocalDateTime(localIso: string) {
    const [date = '', timeRaw = ''] = localIso.split('T')
    return { date, time: timeRaw.slice(0, 5) }
}

export function formatBranchInstant(isoUtc: string, timeZone: string, language: Language) {
    const parsed = new Date(isoUtc)
    if (Number.isNaN(parsed.getTime())) return isoUtc
    return new Intl.DateTimeFormat(localeTag[language], {
        year: 'numeric',
        month: 'short',
        day: '2-digit',
        hour: '2-digit',
        minute: '2-digit',
        hour12: false,
        timeZone,
    }).format(parsed)
}

export function formatLocalRange(localStart: string, localEnd: string, language: Language) {
    const start = splitLocalDateTime(localStart)
    const end = splitLocalDateTime(localEnd)
    const [y, m, d] = start.date.split('-').map(Number)
    const dateLabel =
        y && m && d
            ? new Intl.DateTimeFormat(localeTag[language], {
                  weekday: 'short',
                  year: 'numeric',
                  month: 'short',
                  day: '2-digit',
                  timeZone: 'UTC',
              }).format(new Date(Date.UTC(y, m - 1, d)))
            : start.date

    if (start.date === end.date) return `${dateLabel} · ${start.time}–${end.time}`
    const shortDate = new Intl.DateTimeFormat(localeTag[language], {
        month: 'short',
        day: '2-digit',
        year: start.date.slice(0, 4) !== end.date.slice(0, 4) ? 'numeric' : undefined,
        timeZone: 'UTC',
    })
    return `${shortDate.format(new Date(start.date))} · ${start.time} → ${shortDate.format(new Date(end.date))} · ${end.time}`
}
