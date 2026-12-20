import { useLayoutEffect, useRef, useState } from 'react'
import { HttpStatusCode, isAxiosError } from 'axios'
import { useToast } from '@/hooks/useToast'
import type { ApiErrorResponse } from '@/api/response'
import type { AdminProps } from '@/features/administration/types/AdminProps'

export function useAdminWrite({ refresh, recheck }: AdminProps) {
    const { saved } = useToast()
    const active = useRef<AbortController | null>(null)
    const locked = useRef(false)
    const [pending, setPending] = useState(false)
    const [failure, setFailure] = useState<Pick<ApiErrorResponse['error'], 'code' | 'fieldErrors'>>()
    const error = failure?.code
    useLayoutEffect(() => {
        const lifetime = new AbortController()
        active.current = lifetime
        return () => lifetime.abort()
    }, [])
    async function run(action: () => Promise<unknown>, onSaved: () => void, onFailed?: () => void) {
        const signal = active.current?.signal
        if (!signal || signal.aborted || locked.current) return
        locked.current = true
        setPending(true)
        setFailure(undefined)
        try {
            await action()
            if (!signal.aborted) {
                saved()
                onSaved()
                refresh()
            }
        } catch (cause) {
            if (signal.aborted) return
            const response = isAxiosError<ApiErrorResponse>(cause) ? cause.response : undefined
            const code = response?.data?.error?.code ?? 'network.unknown'
            setFailure({ code, fieldErrors: response?.data?.error?.fieldErrors })
            onFailed?.()
            if (response?.status === HttpStatusCode.Unauthorized) recheck()
            if (
                code === 'authorization.permission_denied' ||
                code === 'authorization.scope_not_found' ||
                code === 'authorization.feature_disabled'
            )
                refresh()
        } finally {
            locked.current = false
            if (!signal.aborted) setPending(false)
        }
    }
    const reloadRequired =
        error?.endsWith('.stale_version') ||
        error === 'network.unknown' ||
        error === 'server.unexpected' ||
        error === 'dependency.unavailable'
    return {
        run,
        pending,
        error,
        fieldErrors: failure?.fieldErrors,
        reloadRequired,
        reset: () => setFailure(undefined),
    }
}
