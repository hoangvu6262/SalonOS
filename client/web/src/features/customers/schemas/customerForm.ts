import { z } from 'zod'
export const customerForm = z
    .object({
        fullName: z.string().trim().min(1, 'required'),
        phone: z
            .string()
            .trim()
            .refine(v => !v || /^\+?[0-9]+$/.test(v.replace(/[\s().-]/g, '')), 'invalidPhone'),
        email: z
            .string()
            .trim()
            .refine(v => !v || z.email().safeParse(v).success, 'invalidEmail'),
        acquisitionSourceId: z.string().nullable(),
        responsibleEmployeeIds: z.array(z.string()),
    })
    .refine(v => !!(v.phone || v.email), { path: ['phone'], message: 'contact' })
export const customerSearch = z.object({ query: z.string().trim() })
