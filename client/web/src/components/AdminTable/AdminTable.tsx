import type { ReactNode } from 'react'
import { Paper, Table, TableBody, TableCell, TableHead, TableRow } from '@mui/material'
import '@/assets/scss/AdminTable.scss'

type Column<Row> = { key: string; label: ReactNode; render: (row: Row) => ReactNode; actions?: boolean }

type Props<Row> = {
    label: string
    columns: readonly Column<Row>[]
    rows: readonly Row[]
    scrollOnMobile?: boolean
    rowKey: (row: Row) => string
}

export function AdminTable<Row>({ label, columns, rows, rowKey, scrollOnMobile }: Props<Row>) {
    return (
        <Paper variant="outlined" className="admin-table-surface">
            <Table
                stickyHeader
                className={scrollOnMobile ? 'admin-table' : 'admin-table admin-table--stack'}
                aria-label={label}
                role="table"
            >
                <TableHead role="rowgroup">
                    <TableRow role="row">
                        {columns.map(column => (
                            <TableCell
                                key={column.key}
                                align={column.actions ? 'right' : 'left'}
                                className={column.actions ? 'admin-table__actions' : undefined}
                                role="columnheader"
                                scope="col"
                            >
                                {column.label}
                            </TableCell>
                        ))}
                    </TableRow>
                </TableHead>
                <TableBody role="rowgroup">
                    {rows.map(row => (
                        <TableRow key={rowKey(row)} hover role="row">
                            {columns.map((column, index) => (
                                <TableCell
                                    key={column.key}
                                    role={index === 0 ? 'rowheader' : 'cell'}
                                    component={index === 0 ? 'th' : 'td'}
                                    scope={index === 0 ? 'row' : undefined}
                                    align={column.actions ? 'right' : 'left'}
                                    className={column.actions ? 'admin-table__actions' : undefined}
                                >
                                    {!scrollOnMobile && index !== 0 && !column.actions && (
                                        <span className="admin-table__mobile-label" aria-hidden="true">
                                            {column.label}
                                        </span>
                                    )}
                                    {column.render(row)}
                                </TableCell>
                            ))}
                        </TableRow>
                    ))}
                </TableBody>
            </Table>
        </Paper>
    )
}
