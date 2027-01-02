import { useEffect, useState } from 'react'
import type { AppointmentsApi, CheckAppointmentResult } from '@/api/appointments'
import { appointmentScheduleSchema, type AppointmentFormValues } from '@/features/appointments/schemas/appointment'
import { appointmentErrorMessage } from '@/features/appointments/utils/errorMessage'
import { useLanguage } from '@/hooks/useLanguage'

const checkDelayMs = 180
type Params = Pick<AppointmentFormValues, 'date' | 'startTime' | 'endTime' | 'serviceIds'> & {
    api: AppointmentsApi
    enabled: boolean
    appointmentId?: string
    version?: number
    localEnd: string | null
}

export function useAppointmentAvailability({
    api,
    enabled,
    appointmentId,
    version,
    date,
    startTime,
    endTime,
    serviceIds,
    localEnd,
}: Params) {
    const { language } = useLanguage()
    const [checkAttempt, setCheckAttempt] = useState(0)
    const retryCheck = () => setCheckAttempt(value => value + 1)
    const [checkState, setCheckState] = useState<{
        key: string
        result: CheckAppointmentResult | null
        error: string | null
    } | null>(null)
    const canRunCheck = enabled && appointmentScheduleSchema.safeParse({ date, startTime, endTime, serviceIds }).success
    const checkKey = canRunCheck
        ? JSON.stringify([appointmentId, version, checkAttempt, date, startTime, localEnd, serviceIds, language])
        : ''

    useEffect(() => {
        if (!canRunCheck) return
        const controller = new AbortController()
        const timer = window.setTimeout(() => {
            void api
                .check(
                    {
                        localStart: `${date}T${startTime}:00`,
                        localEnd,
                        excludeAppointmentId: appointmentId,
                        serviceIds,
                    },
                    controller.signal
                )
                .then(res => {
                    if (!controller.signal.aborted) {
                        setCheckState({ key: checkKey, result: res, error: null })
                    }
                })
                .catch(err => {
                    if (!controller.signal.aborted) {
                        setCheckState({ key: checkKey, result: null, error: appointmentErrorMessage(err, language) })
                    }
                })
        }, checkDelayMs)

        return () => {
            window.clearTimeout(timer)
            controller.abort()
        }
    }, [api, canRunCheck, checkKey, appointmentId, version, date, startTime, localEnd, serviceIds, language])

    const checkLoading = canRunCheck && checkState?.key !== checkKey
    const checkResult = canRunCheck && checkState?.key === checkKey ? (checkState?.result ?? null) : null
    const checkError = canRunCheck && checkState?.key === checkKey ? checkState.error : null

    return { canRunCheck, checkLoading, checkResult, checkError, retryCheck }
}
