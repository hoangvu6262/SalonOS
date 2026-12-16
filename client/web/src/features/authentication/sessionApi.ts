import { z } from 'zod'
import { apiClient } from '../../api/client'

export const signInSchema = z.object({
  email: z.string().trim().pipe(z.email()),
  password: z.string().min(1),
})

export type Credentials = z.infer<typeof signInSchema>

export type Session = {
  accountId: string
  email: string
  expiresAt: string
  organizations: { id: string; name: string; memberId: string }[]
}

const authPath = '/api/auth'

export const sessionApi = {
  restore: (signal: AbortSignal) => apiClient.get<Session>(`${authPath}/session`, { signal }),
  login: (credentials: Credentials) => apiClient.post<Session>(`${authPath}/login`, credentials),
  logout: () => apiClient.post(`${authPath}/logout`),
}
