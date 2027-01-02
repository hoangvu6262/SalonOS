import axios, { HttpStatusCode, isAxiosError } from 'axios'
import { environment } from '@/config/environment'
import { system } from '@/constants/system'

export const apiClient = axios.create({
    baseURL: environment.VITE_API_BASE_URL,
    timeout: system.apiTimeoutMs,
    headers: { common: { 'X-SalonOS-Request': '1' } },
})

export function isTransientRequestError(error: unknown) {
    if (!isAxiosError(error)) return false
    const status = error.response?.status
    return !status || status === HttpStatusCode.RequestTimeout || status >= HttpStatusCode.InternalServerError
}
