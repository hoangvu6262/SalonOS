import { useEffect } from 'react'
import { HubConnectionBuilder } from '@microsoft/signalr'

const hubPath = '/hubs/notifications'
const changedEvent = 'NotificationsChanged'
const gmailChangedEvent = 'GmailConnectionsChanged'
const subscribeGmail = 'SubscribeGmail'
const initialRetryMs = 5000

export function useNotificationRefresh(refresh: () => void, organizationId?: string, branchId?: string | null) {
    useEffect(() => {
        const connection = new HubConnectionBuilder()
            .withUrl(hubPath, { headers: { 'X-SalonOS-Request': '1' } })
            .withAutomaticReconnect()
            .build()
        let disposed = false
        let retry: ReturnType<typeof setTimeout> | undefined
        const subscribe = async () => {
            if (organizationId) await connection.invoke(subscribeGmail, organizationId, branchId ?? null)
            if (!disposed) refresh()
        }
        const start = async () => {
            try {
                await connection.start()
            } catch {
                if (!disposed) retry = setTimeout(() => void start(), initialRetryMs)
                return
            }
            try {
                await subscribe()
            } catch {
                if (!disposed) await connection.stop()
            }
        }
        connection.on(organizationId ? gmailChangedEvent : changedEvent, refresh)
        connection.onreconnected(async () => {
            try {
                await subscribe()
            } catch {
                if (!disposed) await connection.stop()
            }
        })
        connection.onclose(() => {
            if (!disposed) retry = setTimeout(() => void start(), initialRetryMs)
        })
        window.addEventListener('focus', refresh)
        void start()
        return () => {
            disposed = true
            clearTimeout(retry)
            window.removeEventListener('focus', refresh)
            void connection.stop()
        }
    }, [refresh, organizationId, branchId])
}
