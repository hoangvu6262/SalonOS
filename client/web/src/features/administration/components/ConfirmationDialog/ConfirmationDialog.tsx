import { useId } from 'react'
import { Button, Typography } from '@mui/material'
import { Modal } from '@/components/Modal/Modal'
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
    const descriptionId = useId()
    return (
        <Modal
            open={props.open}
            title={props.title}
            closeLabel={t('close')}
            onClose={props.onCancel}
            busy={props.pending}
            descriptionId={descriptionId}
            actions={
                <>
                    <Button autoFocus disabled={props.pending} onClick={props.onCancel}>
                        {t('cancel')}
                    </Button>
                    <Button
                        variant="contained"
                        disableElevation
                        color="error"
                        disabled={props.pending}
                        onClick={props.onConfirm}
                    >
                        {props.confirmLabel ?? t('confirm')}
                    </Button>
                </>
            }
        >
            <Typography component="p" id={descriptionId}>
                {props.description}
            </Typography>
        </Modal>
    )
}
