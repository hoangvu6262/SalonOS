import { z } from 'zod'
import { apiClient } from '../../api/client'
import type { ApiResponse } from '../../api/response'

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
  restore: async (signal: AbortSignal) =>
    (await apiClient.get<ApiResponse<Session>>(`${authPath}/session`, { signal })).data.data,
  login: async (credentials: Credentials) =>
    (await apiClient.post<ApiResponse<Session>>(`${authPath}/login`, credentials)).data.data,
  logout: () => apiClient.post<ApiResponse<null>>(`${authPath}/logout`),
}
