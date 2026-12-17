import { z } from 'zod'
import { system } from '@/constants/system'

const environmentSchema = z.object({
    VITE_API_BASE_URL: z
        .string()
        .refine(
            value => value === system.emptyApiBaseUrl || /^\/(?!\/)/.test(value) || /^https?:\/\//.test(value),
            'VITE_API_BASE_URL must be an HTTP(S) URL or a root-relative path.'
        ),
})

export const environment = environmentSchema.parse({
    VITE_API_BASE_URL: import.meta.env.VITE_API_BASE_URL ?? system.emptyApiBaseUrl,
})
