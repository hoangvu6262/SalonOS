import type { ReactNode } from 'react'
import { IconButton, Tooltip } from '@mui/material'

type Props = { label: string; children: ReactNode; onClick: () => void; disabled?: boolean; destructive?: boolean }

export function RowAction({ label, children, onClick, disabled, destructive }: Props) {
    return (
        <Tooltip title={label}>
            <span>
                <IconButton
                    aria-label={label}
                    color={destructive ? 'error' : 'primary'}
                    disabled={disabled}
                    onClick={onClick}
                >
                    {children}
                </IconButton>
            </span>
        </Tooltip>
    )
}
