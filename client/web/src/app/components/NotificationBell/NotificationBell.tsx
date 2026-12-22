import { useCallback, useEffect, useRef, useState } from 'react'
import { Badge, Box, Button, IconButton, Menu, MenuItem, Stack, Typography } from '@mui/material'
import NotificationsNoneOutlined from '@mui/icons-material/NotificationsNoneOutlined'
import { markNotificationRead, readNotifications } from '@/api/notifications'
import { useLanguage } from '@/hooks/useLanguage'
import { useScopedRead } from '@/hooks/useScopedRead'
import { useNotificationRefresh } from '@/hooks/useNotificationRefresh'
import { notificationMessages } from '@/locales/notifications'
import { routes } from '@/routes/workspace'

export function NotificationBell({
    organizationId,
    branchId,
    canOpenGmail,
}: {
    organizationId: string
    branchId: string | null
    canOpenGmail: boolean
}) {
    const { language } = useLanguage()
    const copy = notificationMessages[language]
    const [anchor, setAnchor] = useState<HTMLElement | null>(null)
    const [marking, setMarking] = useState(false)
    const [markError, setMarkError] = useState(false)
    const mutation = useRef<AbortController | null>(null)
    const load = useCallback(
        (signal: AbortSignal) => readNotifications(organizationId, branchId, signal),
        [organizationId, branchId]
    )
    const { state, retry } = useScopedRead(JSON.stringify([organizationId, branchId]), load)
    useNotificationRefresh(retry)
    useEffect(() => () => mutation.current?.abort(), [])
    const page = state.status === 'ready' ? state.data : undefined

    const markRead = async (id: string | null) => {
        if (mutation.current) return
        const request = new AbortController()
        mutation.current = request
        setMarking(true)
        setMarkError(false)
        try {
            await markNotificationRead(organizationId, branchId, id, request.signal)
            if (request.signal.aborted) return
            retry()
            if (id && canOpenGmail) {
                setAnchor(null)
                window.location.hash = routes.gmail
            }
        } catch {
            if (!request.signal.aborted) setMarkError(true)
        } finally {
            if (!request.signal.aborted) setMarking(false)
            mutation.current = null
        }
    }

    return (
        <>
            <IconButton
                aria-label={copy.title + (page?.unreadCount ? ' (' + page.unreadCount + ' ' + copy.unread + ')' : '')}
                aria-haspopup="menu"
                aria-expanded={!!anchor}
                onClick={event => {
                    setAnchor(event.currentTarget)
                    retry()
                }}
            >
                <Badge badgeContent={page?.unreadCount ?? 0} color="error">
                    <NotificationsNoneOutlined />
                </Badge>
            </IconButton>
            <Menu
                anchorEl={anchor}
                open={!!anchor}
                onClose={() => setAnchor(null)}
                slotProps={{ paper: { sx: { width: 360, maxWidth: 'calc(100vw - 32px)' } } }}
            >
                <Box sx={{ px: 2, py: 1 }}>
                    <Stack direction="row" justifyContent="space-between" alignItems="center" spacing={1}>
                        <Typography fontWeight={700}>{copy.title}</Typography>
                        <Button
                            size="small"
                            disabled={!page?.unreadCount || marking}
                            onClick={() => void markRead(null)}
                        >
                            {copy.markAll}
                        </Button>
                    </Stack>
                    {state.status === 'loading' && <Typography role="status">{copy.loading}</Typography>}
                    {state.status === 'failed' && (
                        <Typography role="alert">
                            {copy.error} <Button onClick={retry}>{copy.retry}</Button>
                        </Typography>
                    )}
                    {markError && <Typography role="alert">{copy.readError}</Typography>}
                    {page && !page.items.length && <Typography color="text.secondary">{copy.empty}</Typography>}
                </Box>
                {page?.items.map(item => (
                    <MenuItem
                        key={item.id}
                        selected={!item.readAt}
                        disabled={marking}
                        onClick={() => void markRead(item.id)}
                        sx={{ whiteSpace: 'normal', alignItems: 'flex-start' }}
                    >
                        <Stack spacing={0.5}>
                            <Typography fontWeight={item.readAt ? 400 : 700}>
                                {copy[item.eventType] ?? copy.other}
                            </Typography>
                            <Typography variant="caption" color="text.secondary">
                                {new Date(item.createdAt).toLocaleString(language)}
                                {!item.readAt && ' · ' + copy.unread}
                            </Typography>
                        </Stack>
                    </MenuItem>
                ))}
            </Menu>
        </>
    )
}
