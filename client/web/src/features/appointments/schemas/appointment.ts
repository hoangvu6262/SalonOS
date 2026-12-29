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

export const createAppointmentSchema = z
    .object({
        customerMode: z.enum(['existing', 'new']),
        customerId: z.string(),
        customerFullName: z.string(),
        customerPhone: z.string(),
        customerEmail: z.string(),
        serviceIds: z.array(z.string()).min(1, 'servicesRequired'),
        date: z.string().regex(isoDatePattern, 'dateRequired'),
        startTime: z.string().regex(timePattern, 'timeRequired'),
        endTime: z.string().refine(v => v === '' || timePattern.test(v), 'timeRequired'),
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
        if (data.endTime && data.endTime <= data.startTime) {
            ctx.addIssue({ code: z.ZodIssueCode.custom, message: 'endAfterStart', path: ['endTime'] })
        }
    })

export type CreateAppointmentFormValues = z.infer<typeof createAppointmentSchema>

export const rescheduleAppointmentSchema = z
    .object({
        date: z.string().regex(isoDatePattern, 'dateRequired'),
        startTime: z.string().regex(timePattern, 'timeRequired'),
        endTime: z.string().refine(v => v === '' || timePattern.test(v), 'timeRequired'),
        serviceIds: z.array(z.string()).min(1, 'servicesRequired'),
    })
    .superRefine((data, ctx) => {
        if (data.endTime && data.endTime <= data.startTime) {
            ctx.addIssue({ code: z.ZodIssueCode.custom, message: 'endAfterStart', path: ['endTime'] })
        }
    })

export type RescheduleAppointmentFormValues = z.infer<typeof rescheduleAppointmentSchema>

export const assignAppointmentSchema = z.object({
    employeeId: z.string().min(1, 'employeeRequired'),
    confirm: z.boolean(),
})

export type AssignAppointmentFormValues = z.infer<typeof assignAppointmentSchema>

export const cancelAppointmentSchema = z.object({ reason: z.string().max(500, 'reasonTooLong') })

export type CancelAppointmentFormValues = z.infer<typeof cancelAppointmentSchema>
