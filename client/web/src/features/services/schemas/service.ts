import { z } from 'zod'
const optionalDuration = z.number().int().positive().nullable()
const optionalBuffer = z.number().int().nonnegative().nullable()
export const serviceEdit = z.object({
    code: z.string().trim().min(1),
    name: z.string().trim().min(1),
    isActive: z.boolean(),
    defaultMinutes: optionalDuration,
    expectedVersion: z.number().int().nonnegative(),
})
export const offeringEdit = z.object({
    enabled: z.boolean(),
    durationMinutes: optionalDuration,
    bufferMinutes: optionalBuffer,
    employeeIds: z.array(z.uuid()).nullable(),
    expectedVersion: z.number().int().nonnegative(),
})
export const bufferEdit = z.object({ bufferMinutes: optionalBuffer, expectedVersion: z.number().int().nonnegative() })
export const organizationBufferEdit = bufferEdit.extend({ bufferMinutes: z.number().int().nonnegative() })
export const searchSchema = z.object({ search: z.string() })
