import { useCallback, useEffect, useRef, useState } from 'react'
import { HttpStatusCode, isAxiosError } from 'axios'
import { isTransientRequestError } from '@/api/client'
import { sessionApi, type Session } from '@/api/session'
import type { Credentials } from '@/features/authentication/schemas/signIn'

type State =
    | { status: 'checking' | 'unavailable' | 'signingOut' | 'logoutFailed' }
    | { status: 'anonymous'; notice?: 'expired' }
    | { status: 'authenticated'; session: Session; blocked?: boolean; recoveryId?: number }

const channelName = 'salonos.auth'
const refreshIntervalMs = 60_000
const pendingLogoutKey = 'salonos.pendingLogout'

export function useSession() {
    const [state, setState] = useState<State>(() => ({
        status: localStorage.getItem(pendingLogoutKey) ? 'logoutFailed' : 'checking',
    }))
    const request = useRef<AbortController | null>(null)
    const channel = useRef<BroadcastChannel | null>(null)

    const restore = useCallback(async (wasSignedIn = false) => {
        request.current?.abort()
        if (localStorage.getItem(pendingLogoutKey)) return
        const controller = new AbortController()
        request.current = controller
        try {
            const data = await sessionApi.restore(controller.signal)
            if (controller.signal.aborted) return
            setState(previous => ({
                status: 'authenticated',
                session: data,
                recoveryId:
                    previous.status === 'authenticated' && previous.session.accountId === data.accountId
                        ? (previous.recoveryId ?? 0) + (previous.blocked ? 1 : 0)
                        : 0,
            }))
        } catch (error) {
            if (controller.signal.aborted) return
            if (isAxiosError(error) && error.response?.status === HttpStatusCode.Unauthorized) {
                setState({ status: 'anonymous', notice: wasSignedIn ? 'expired' : undefined })
            } else {
                setState(previous =>
                    wasSignedIn && isTransientRequestError(error) && previous.status === 'authenticated'
                        ? { ...previous, blocked: true }
                        : { status: 'unavailable' }
                )
            }
        }
    }, [])

    useEffect(() => {
        const events = new BroadcastChannel(channelName)
        channel.current = events
        const refresh = () => {
            request.current?.abort()
            if (localStorage.getItem(pendingLogoutKey)) {
                setState({ status: 'logoutFailed' })
                return
            }
            setState({ status: 'checking' })
            void restore()
        }
        const onShow = (event: PageTransitionEvent) => {
            if (event.persisted) refresh()
        }
        const onHide = () => {
            request.current?.abort()
            setState({ status: 'checking' })
        }
        events.onmessage = refresh
        window.addEventListener('pageshow', onShow)
        window.addEventListener('pagehide', onHide)
        // Defer startup until mount settles so StrictMode cleanup cancels the discarded request.
        const startup = window.setTimeout(() => void restore(), 0)
        return () => {
            window.clearTimeout(startup)
            window.removeEventListener('pageshow', onShow)
            window.removeEventListener('pagehide', onHide)
            request.current?.abort()
            events.close()
        }
    }, [restore])

    useEffect(() => {
        if (state.status !== 'authenticated') return
        const refresh = () => {
            if (!document.hidden) void restore(true)
        }
        const timer = window.setInterval(refresh, refreshIntervalMs)
        const expiry = window.setTimeout(
            () => {
                request.current?.abort()
                setState({ status: 'anonymous', notice: 'expired' })
            },
            Math.max(0, Date.parse(state.session.expiresAt) - Date.now())
        )
        window.addEventListener('focus', refresh)
        document.addEventListener('visibilitychange', refresh)
        return () => {
            window.clearTimeout(expiry)
            window.clearInterval(timer)
            window.removeEventListener('focus', refresh)
            document.removeEventListener('visibilitychange', refresh)
        }
    }, [state, restore])

    async function login(credentials: Credentials) {
        request.current?.abort()
        const data = await sessionApi.login(credentials)
        setState({ status: 'authenticated', session: data })
        channel.current?.postMessage(null)
    }

    async function logout() {
        request.current?.abort()
        setState({ status: 'signingOut' })
        // Persist only a retry flag so a reload during an outage cannot reveal the previous session.
        localStorage.setItem(pendingLogoutKey, '1')
        channel.current?.postMessage(null)
        try {
            await sessionApi.logout()
            localStorage.removeItem(pendingLogoutKey)
            setState({ status: 'anonymous' })
            channel.current?.postMessage(null)
        } catch {
            setState({ status: 'logoutFailed' })
        }
    }

    return { state, login, logout, restore }
}
