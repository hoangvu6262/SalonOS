import { useId, type ReactNode } from 'react'
import {
    Dialog,
    DialogActions,
    DialogContent,
    DialogTitle,
    IconButton,
    Tooltip,
    useMediaQuery,
    useTheme,
} from '@mui/material'
import CloseRounded from '@mui/icons-material/CloseRounded'
import './Modal.scss'

type Props = {
    open: boolean
    title: string
    closeLabel: string
    onClose: () => void
    children: ReactNode
    actions: ReactNode
    headerActions?: ReactNode
    descriptionId?: string
    size?: 'compact' | 'wide'
    busy?: boolean
    className?: string
}

export function Modal({
    open,
    title,
    closeLabel,
    onClose,
    children,
    actions,
    headerActions,
    descriptionId,
    size = 'compact',
    busy = false,
    className,
}: Props) {
    const titleId = useId()
    const theme = useTheme()
    const compactScreen = useMediaQuery(theme.breakpoints.down('sm'))
    const fullScreen = size === 'wide' && compactScreen
    return (
        <Dialog
            open={open}
            fullWidth
            maxWidth={size === 'wide' ? 'md' : 'xs'}
            fullScreen={fullScreen}
            onClose={busy ? undefined : onClose}
            scroll="paper"
            aria-labelledby={titleId}
            aria-describedby={descriptionId}
            slotProps={{ paper: { className: className ? `salon-modal ${className}` : 'salon-modal' } }}
        >
            <header className="salon-modal__header">
                <DialogTitle id={titleId}>{title}</DialogTitle>
                <div className="salon-modal__header-actions">
                    {headerActions}
                    <Tooltip title={closeLabel}>
                        <span>
                            <IconButton aria-label={closeLabel} onClick={onClose} disabled={busy} size="small">
                                <CloseRounded fontSize="small" />
                            </IconButton>
                        </span>
                    </Tooltip>
                </div>
            </header>
            <DialogContent dividers className="salon-modal__content">
                {children}
            </DialogContent>
            <DialogActions className="salon-modal__footer">{actions}</DialogActions>
        </Dialog>
    )
}
