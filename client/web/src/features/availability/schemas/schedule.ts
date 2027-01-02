import { z } from 'zod'
export const minutesPerHour = 60
export const timeStepMinutes = 15
export const minutesPerDay = 24 * minutesPerHour
export const weekdays = [1, 2, 3, 4, 5, 6, 0]
export const filters = z.object({ week: z.iso.date(), employee: z.string(), scheduledOnly: z.boolean() })
const timePattern = /^([01]\d|2[0-3]):[0-5]\d$/
const time = z.string().regex(timePattern)
export function isClockTime(value: string) {
    return timePattern.test(value)
}
const period = z
    .object({ start: time, end: z.union([time, z.literal('24:00')]) })
    .refine(p => p.start < p.end, { path: ['end'], message: 'order' })
export const scheduleForm = z
    .object({
        employee: z.string().min(1),
        days: z.array(z.number().int().min(0).max(6)),
        date: z.iso.date().nullable(),
        off: z.boolean(),
        periods: z.array(period),
    })
    .superRefine((value, ctx) => {
        if (value.date === null && !value.days.length)
            ctx.addIssue({ code: 'custom', path: ['days'], message: 'required' })
        if (value.date !== null && !value.off && !value.periods.length)
            ctx.addIssue({ code: 'custom', path: ['periods'], message: 'required' })
        value.periods.forEach((p, i) => {
            const conflict = value.periods.findIndex((q, j) => j < i && p.start < q.end && q.start < p.end)
            if (conflict >= 0) ctx.addIssue({ code: 'custom', path: ['periods', i, 'start'], message: 'overlap' })
        })
    })
export function scheduleFormForWeek(start: string, end: string) {
    return scheduleForm.refine(value => value.date === null || (value.date >= start && value.date <= end), {
        path: ['date'],
        message: 'dateInWeek',
    })
}

export function toMinutes(value: string) {
    const [h, m] = value.split(':').map(Number)
    return h * minutesPerHour + m
}
export function clock(value: number) {
    return [Math.floor(value / minutesPerHour), value % minutesPerHour].map(v => String(v).padStart(2, '0')).join(':')
}
export const startTimeOptions = Array.from({ length: minutesPerDay / timeStepMinutes }, (_, i) =>
    clock(i * timeStepMinutes)
)
export const endTimeOptions = Array.from({ length: minutesPerDay / timeStepMinutes }, (_, i) =>
    clock((i + 1) * timeStepMinutes)
)
export function dayAt(date: string, offset: number) {
    const day = new Date(date + 'T00:00:00Z')
    day.setUTCDate(day.getUTCDate() + offset)
    return day.toISOString().split('T')[0]
}
export function startOfWeek(date: string) {
    return dayAt(date, -weekdays.indexOf(new Date(date + 'T00:00:00Z').getUTCDay()))
}
