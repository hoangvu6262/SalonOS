import { z } from 'zod'
import type { CatalogInput } from '@/api/catalogs'

const nameLimit = 64
const noteLimit = 512
const maximumPercent = 100
// Validate the integer part as text to retain all 19 significant digits.
const amountPattern = /^(?:0|[1-9]\d{0,14})(?:\.\d{1,4})?$/
export const zeroFee = (value: string) => /^0(?:\.0{1,4})?$/.test(value.trim())
const paymentMethodSchema = z.object({
    kind: z.literal('paymentMethods'),
    name: z.string().trim().min(1, 'required').max(nameLimit, 'tooLong'),
    note: z.string().trim().max(noteLimit, 'tooLong'),
    percentage: z
        .string()
        .trim()
        .refine(value => amountPattern.test(value) && Number(value) <= maximumPercent, 'invalidPercent'),
})
const customerSourceSchema = paymentMethodSchema
    .extend({
        kind: z.literal('customerSources'),
        fixedFee: z.string().trim().regex(amountPattern, 'invalidAmount'),
        currency: z.string().trim(),
    })
    .refine(value => zeroFee(value.fixedFee) || /^[a-zA-Z]{3}$/.test(value.currency), {
        path: ['currency'],
        message: 'invalidCurrency',
    })

export const catalogSchema = z.discriminatedUnion('kind', [paymentMethodSchema, customerSourceSchema])
export type CatalogForm = z.infer<typeof catalogSchema>
export const searchSchema = z.object({ query: z.string().trim() })

export function toCatalogInput(form: CatalogForm): CatalogInput {
    const { name, note, percentage, kind } = form
    const values = { name, note, percentage }
    if (kind === 'paymentMethods') return { kind, values }
    return {
        kind,
        values: {
            ...values,
            fixedFee: form.fixedFee,
            currency: zeroFee(form.fixedFee) ? null : form.currency.toUpperCase(),
        },
    }
}
