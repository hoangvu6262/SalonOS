import { useState, useEffect, useRef } from 'react'
import { isAxiosError } from 'axios'
import { rememberGmailScope, clearGmailReturn, resultKey, type Action } from '@/api/gmail'
type Notice = 'connected' | 'saved' | 'queued' | 'revocation' | 'failedConsent' | 'error' | 'configuration'
const refreshMs = 15000
export function useGmailAction(retry: () => void, org: string, branch: string | null) {
    const [busy, setBusy] = useState(false)
    const [notice, setNotice] = useState<Notice | undefined>(() => {
        const result = sessionStorage.getItem(resultKey)
        return result === 'connected' ? 'connected' : result ? 'failedConsent' : undefined
    })
    const active = useRef<AbortController | null>(null)
    useEffect(() => {
        clearGmailReturn()
        const lifetime = new AbortController()
        active.current = lifetime
        const timer = setInterval(retry, refreshMs)
        return () => {
            clearInterval(timer)
            lifetime.abort()
        }
    }, [retry])
    async function run(call: (signal: AbortSignal) => Promise<string | boolean>, action: Action | 'authorize') {
        const signal = active.current?.signal
        if (!signal || signal.aborted || busy) return
        setNotice(undefined)
        setBusy(true)
        try {
            const result = await call(signal)
            if (signal.aborted) return
            if ((action === 'authorize' || action === 'reconnect') && typeof result === 'string') {
                rememberGmailScope(org, branch)
                window.location.assign(result)
                return
            }
            setNotice(result === false ? 'revocation' : action === 'sync' ? 'queued' : 'saved')
            retry()
        } catch (e) {
            if (signal.aborted) return
            setNotice(
                isAxiosError(e) && e.response?.data?.error?.code === 'gmail.configuration' ? 'configuration' : 'error'
            )
            retry()
        } finally {
            if (!signal.aborted) setBusy(false)
        }
    }
    return { busy, notice, setNotice, run }
}
