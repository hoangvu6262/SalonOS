import { Button, Dialog, DialogActions, DialogContent, DialogTitle } from '@mui/material'
import { useAdminCopy } from '@/hooks/useAdminCopy'

type ConfirmationProps = {
    open: boolean
    title: string
    description: string
    pending: boolean
    onCancel: () => void
    onConfirm: () => void
    confirmLabel?: string
}
export function ConfirmationDialog(props: ConfirmationProps) {
    const { t } = useAdminCopy()
    return (
        <Dialog
            open={props.open}
            onClose={props.pending ? undefined : props.onCancel}
            aria-labelledby="confirmation-title"
            aria-describedby="confirmation-body"
        >
            <DialogTitle id="confirmation-title">{props.title}</DialogTitle>
            <DialogContent id="confirmation-body">{props.description}</DialogContent>
            <DialogActions>
                <Button autoFocus disabled={props.pending} onClick={props.onCancel}>
                    {t('cancel')}
                </Button>
                <Button color="error" disabled={props.pending} onClick={props.onConfirm}>
                    {props.confirmLabel ?? t('confirm')}
                </Button>
            </DialogActions>
        </Dialog>
    )
}
