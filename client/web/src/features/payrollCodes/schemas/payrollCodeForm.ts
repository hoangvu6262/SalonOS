import { z } from 'zod'
import { commissionModes, employmentTypes, type RateInput } from '@/api/payrollCodes'

export type EditorMode = 'create' | 'description' | 'revision'

const codeLimit = 64
const descriptionLimit = 512
const amountPattern = /^(?:0|[1-9]\d{0,14})(?:\.\d{1,4})?$/
const currencyPattern = /^[A-Z]{3}$/

const fields = z.object({
    code: z.string().trim(),
    description: z.string().trim(),
    employmentType: z.enum(employmentTypes),
    effectiveFrom: z.string(),
    currency: z.string().trim().toUpperCase(),
    monthlyAmount: z.string().trim(),
    hourlyAmount: z.string().trim(),
    overtimeAmountPerHour: z.string().trim(),
    commissionMode: z.enum(commissionModes),
    commissionValue: z.string().trim(),
})
export type PayrollCodeForm = z.infer<typeof fields>

export function payrollCodeSchema(mode: EditorMode, latestDate?: string) {
    return fields.superRefine((value, ctx) => {
        function issue(field: keyof PayrollCodeForm, message: string) {
            ctx.addIssue({ code: 'custom', path: [field], message })
        }
        function amount(field: keyof PayrollCodeForm, required: boolean) {
            const amountValue = value[field]
            if (amountValue === '') {
                if (required) issue(field, 'required')
            } else if (!amountPattern.test(amountValue)) issue(field, 'invalidAmount')
        }

        if (mode === 'create') {
            if (!value.code) issue('code', 'required')
            else if (value.code.length > codeLimit) issue('code', 'tooLong')
        }
        if (mode !== 'revision' && value.description.length > descriptionLimit) issue('description', 'tooLong')
        if (mode === 'description') return

        if (!z.iso.date().safeParse(value.effectiveFrom).success || value.effectiveFrom === '0001-01-01') {
            issue('effectiveFrom', 'invalidDate')
        } else if (latestDate && value.effectiveFrom <= latestDate) {
            issue('effectiveFrom', 'dateMustBeLater')
        }
        if (!currencyPattern.test(value.currency)) issue('currency', 'invalidCurrency')
        amount(value.employmentType === employmentTypes.fullTime ? 'monthlyAmount' : 'hourlyAmount', true)
        amount('overtimeAmountPerHour', false)
        if (value.commissionMode !== commissionModes.none) {
            amount('commissionValue', true)
            if (value.commissionMode === commissionModes.percent && Number(value.commissionValue) > 100) {
                issue('commissionValue', 'invalidPercent')
            }
        }
    })
}

export function toRateInput(value: PayrollCodeForm): RateInput {
    return {
        effectiveFrom: value.effectiveFrom,
        currency: value.currency,
        monthlyAmount: value.employmentType === employmentTypes.fullTime ? value.monthlyAmount : null,
        hourlyAmount: value.employmentType === employmentTypes.partTime ? value.hourlyAmount : null,
        overtimeAmountPerHour: value.overtimeAmountPerHour || null,
        commissionMode: value.commissionMode,
        commissionValue: value.commissionMode === commissionModes.none ? null : value.commissionValue,
    }
}
