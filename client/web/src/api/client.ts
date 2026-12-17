import axios from 'axios'
import { environment } from '@/config/environment'
import { system } from '@/constants/system'

export const apiClient = axios.create({
    baseURL: environment.VITE_API_BASE_URL,
    timeout: system.apiTimeoutMs,
    headers: { common: { 'X-SalonOS-Request': '1' } },
})
