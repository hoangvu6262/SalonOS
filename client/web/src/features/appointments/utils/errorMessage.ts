import { isAxiosError } from 'axios'
import type { ApiErrorResponse } from '@/api/response'
import { appointmentMessages } from '@/locales/appointments'
import type { Language } from '@/locales/languages'

export function extractErrorCode(error: unknown): string | undefined {
    if (!isAxiosError<ApiErrorResponse>(error)) return undefined
    return error.response?.data?.error?.code
}

export function appointmentErrorMessage(error: unknown, language: Language): string {
    const copy = appointmentMessages[language]
    const code = extractErrorCode(error)
    if (code && Object.hasOwn(copy.errors, code)) {
        return copy.errors[code]
    }
    return copy.errors.fallback
}

export function validationText(key: string | undefined, language: Language): string | undefined {
    if (!key) return undefined
    const validation = appointmentMessages[language].validation as Record<string, string>
    return Object.hasOwn(validation, key) ? validation[key] : key
}
