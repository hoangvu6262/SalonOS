import { z } from 'zod'
import type { NewEmployee } from '@/api/employees'

export const employeeDate = z.string().min(1, 'required').pipe(z.iso.date('invalidDate'))

export const employeeFormSchema = z.object({
    email: z.email('emailInvalid'),
    fullName: z.string().trim().min(1, 'required').max(160, 'tooLong'),
    phone: z.string().trim().min(1, 'required').max(40, 'tooLong'),
    startDate: employeeDate,
    branchId: z.string().min(1, 'required'),
    payrollCodeId: z.string().min(1, 'required'),
    travelAllowance: z
        .string()
        .trim()
        .regex(/^\d+(\.\d{1,2})?$/, 'amountInvalid'),
})

export type EmployeeForm = z.infer<typeof employeeFormSchema>

export function toNewEmployee(value: EmployeeForm, revisionId: string): NewEmployee {
    return {
        email: value.email.trim(),
        fullName: value.fullName.trim(),
        phone: value.phone.trim(),
        startDate: value.startDate,
        branches: [{ branchId: value.branchId, effectiveFrom: value.startDate }],
        compensation: {
            payrollCodeId: value.payrollCodeId,
            revisionId,
            effectiveFrom: value.startDate,
            travelAllowance: Number(value.travelAllowance),
        },
    }
}
