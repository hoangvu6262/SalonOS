import type { ReactNode } from 'react'
import { Paper, Table, TableBody, TableCell, TableHead, TableRow } from '@mui/material'
import '@/assets/scss/AdminTable.scss'

type Column<Row> = { key: string; label: string; render: (row: Row) => ReactNode; actions?: boolean }

type Props<Row> = { label: string; columns: readonly Column<Row>[]; rows: readonly Row[]; rowKey: (row: Row) => string }

export function AdminTable<Row>({ label, columns, rows, rowKey }: Props<Row>) {
    return (
        <Paper variant="outlined" className="admin-table-surface">
            <Table stickyHeader className="admin-table" aria-label={label} role="table">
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
                                    {index !== 0 && !column.actions && (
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
