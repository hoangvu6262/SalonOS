import { z } from 'zod'
import { amountPattern } from '@/utils/amount'

const places = 4
const scale = 10n ** BigInt(places)
export function units(value: string) {
    const [whole, fraction = ''] = value.split('.')
    return BigInt(whole) * scale + BigInt(fraction.padEnd(places, '0'))
}
export function showUnits(value: bigint) {
    const fraction = (value % scale).toString().padStart(places, '0').replace(/0+$/, '')
    return (value / scale).toString() + (fraction ? '.' + fraction : '')
}
const amount = z.string().trim().regex(amountPattern, 'invalidAmount')
const positive = amount.refine(value => amountPattern.test(value) && units(value) > 0n, 'positiveAmount')
export const workSchema = z
    .object({
        bookingSourceId: z.string().trim().min(1, 'required'),
        currency: z
            .string()
            .trim()
            .toUpperCase()
            .regex(/^[A-Z]{3}$/, 'invalidCurrency'),
        points: amount,
        discount: amount,
        notes: z.string().trim(),
        payments: z.array(z.object({ methodId: z.string().trim().min(1, 'required'), amount: positive })),
    })
    .refine(draft => draft.payments.length > 0 || (amountPattern.test(draft.points) && units(draft.points) > 0n), {
        path: ['points'],
        message: 'positiveTotal',
    })
export type WorkDraft = z.infer<typeof workSchema>
