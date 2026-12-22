import { z } from 'zod'
import { bookingStatuses, statuses } from '@/api/gmail'
export const bookingFilters = z.object({ search: z.string().trim(), status: z.enum(['', ...bookingStatuses]) })
export const filters = z.object({ search: z.string(), branch: z.string(), status: z.enum(['', ...statuses]) })
export const connection = z
    .object({ scope: z.enum(['shared', 'branch']), branch: z.string().nullable(), date: z.iso.date() })
    .refine(v => v.scope === 'shared' || !!v.branch, { path: ['branch'] })
const initialDays = 7
export function initialDate() {
    const date = new Date()
    date.setDate(date.getDate() - initialDays)
    return new Intl.DateTimeFormat('sv-SE', { year: 'numeric', month: '2-digit', day: '2-digit' }).format(date)
}
