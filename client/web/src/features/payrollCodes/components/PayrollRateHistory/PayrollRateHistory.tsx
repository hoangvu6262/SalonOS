import { useCallback } from 'react'
import { Button, Typography } from '@mui/material'
import { commissionModes, employmentTypes, readPayrollRates, type PayrollCode } from '@/api/payrollCodes'
import { AdminTable } from '@/components/AdminTable/AdminTable'
import { Modal } from '@/components/Modal/Modal'
import { useScopedRead } from '@/hooks/useScopedRead'
import { usePayrollCodeCopy } from '@/hooks/usePayrollCodeCopy'
import { AdminLoading, AdminReadFailure } from '@/features/administration/components/AdminState/AdminState'
import type { AdminProps } from '@/features/administration/types/AdminProps'

export function PayrollRateHistory({
    code,
    onClose,
    ...props
}: AdminProps & { code: PayrollCode; onClose: () => void }) {
    const { t } = usePayrollCodeCopy()
    const load = useCallback(
        (signal: AbortSignal) => readPayrollRates(props.organizationId, code.id, signal),
        [props.organizationId, code.id]
    )
    const { state, retry } = useScopedRead(JSON.stringify([props.organizationId, code.id]), load)
    return (
        <Modal
            open
            size="wide"
            title={t('history')}
            closeLabel={t('close')}
            onClose={onClose}
            actions={<Button onClick={onClose}>{t('close')}</Button>}
        >
            <Typography variant="subtitle1" fontWeight={650} sx={{ mb: 2 }}>
                {code.code}
            </Typography>
            {state.status === 'loading' && <AdminLoading />}
            {state.status === 'failed' && <AdminReadFailure {...props} error={state.error} retry={retry} />}
            {state.status === 'ready' && (
                <AdminTable
                    label={t('history')}
                    rows={state.data}
                    rowKey={rate => rate.id}
                    columns={[
                        { key: 'date', label: t('effectiveFrom'), render: rate => rate.effectiveFrom },
                        {
                            key: 'base',
                            label: t(
                                code.employmentType === employmentTypes.fullTime ? 'monthlyAmount' : 'hourlyAmount'
                            ),
                            render: rate => (rate.monthlyAmount ?? rate.hourlyAmount) + ' ' + rate.currency,
                        },
                        {
                            key: 'overtime',
                            label: t('overtimeAmountPerHour'),
                            render: rate =>
                                rate.overtimeAmountPerHour === null
                                    ? t('emptyValue')
                                    : rate.overtimeAmountPerHour + ' ' + rate.currency,
                        },
                        {
                            key: 'commission',
                            label: t('commissionMode'),
                            render: rate => {
                                if (rate.commissionMode === commissionModes.none) return t('none')
                                return (
                                    rate.commissionValue +
                                    (rate.commissionMode === commissionModes.percent ? '%' : ' ' + rate.currency)
                                )
                            },
                        },
                    ]}
                />
            )}
        </Modal>
    )
}
