import { z } from 'zod'

export const signInSchema = z.object({
  email: z.string().trim().pipe(z.email()),
  password: z.string().min(1),
})

export type Credentials = z.infer<typeof signInSchema>
