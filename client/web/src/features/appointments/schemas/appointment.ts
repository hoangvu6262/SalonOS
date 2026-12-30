import { z } from 'zod'

const isoDatePattern = /^\d{4}-\d{2}-\d{2}$/
const timePattern = /^([01]\d|2[0-3]):[0-5]\d$/

export const appointmentFilterSchema = z
    .object({
        fromDate: z.string().regex(isoDatePattern, 'dateRequired'),
        toDate: z.string().regex(isoDatePattern, 'dateRequired'),
        employeeFilter: z.string(),
        includeCancelled: z.boolean(),
    })
    .refine(value => value.fromDate <= value.toDate, { message: 'invalidDateRange', path: ['toDate'] })

export type AppointmentFilterFormValues = z.infer<typeof appointmentFilterSchema>

export const appointmentScheduleSchema = z
    .object({
        serviceIds: z.array(z.string()).min(1, 'servicesRequired'),
        date: z.string().regex(isoDatePattern, 'dateRequired'),
        startTime: z.string().regex(timePattern, 'timeRequired'),
        endTime: z.string().refine(v => v === '' || timePattern.test(v), 'timeRequired'),
    })
    .refine(data => !data.endTime || data.endTime > data.startTime, { message: 'endAfterStart', path: ['endTime'] })

export const appointmentFormSchema = appointmentScheduleSchema
    .safeExtend({
        customerMode: z.enum(['existing', 'new']),
        customerId: z.string(),
        customerFullName: z.string(),
        customerPhone: z.string(),
        customerEmail: z.string(),
        employeeId: z.string(),
        confirm: z.boolean(),
        notes: z.string().max(2000, 'notesTooLong'),
    })
    .superRefine((data, ctx) => {
        if (data.customerMode === 'existing') {
            if (!data.customerId.trim()) {
                ctx.addIssue({ code: z.ZodIssueCode.custom, message: 'customerRequired', path: ['customerId'] })
            }
        } else {
            if (!data.customerFullName.trim()) {
                ctx.addIssue({
                    code: z.ZodIssueCode.custom,
                    message: 'customerNameRequired',
                    path: ['customerFullName'],
                })
            }
            if (!data.customerPhone.trim() && !data.customerEmail.trim()) {
                ctx.addIssue({ code: z.ZodIssueCode.custom, message: 'contactRequired', path: ['customerPhone'] })
            }
        }
    })

export type AppointmentFormValues = z.infer<typeof appointmentFormSchema>

export const cancelAppointmentSchema = z.object({ reason: z.string().max(500, 'reasonTooLong') })

export type CancelAppointmentFormValues = z.infer<typeof cancelAppointmentSchema>
