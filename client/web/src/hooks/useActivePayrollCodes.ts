import { useCallback } from 'react'
import { listPayrollCodes } from '@/api/payrollCodes'
import { useScopedRead } from '@/hooks/useScopedRead'

export function useActivePayrollCodes(organizationId: string, enabled: boolean) {
    const load = useCallback(
        async (signal: AbortSignal) => {
            if (!enabled) return []
            const codes = await listPayrollCodes(organizationId, '', signal)
            return codes.filter(code => code.isActive)
        },
        [organizationId, enabled]
    )
    const { state, retry } = useScopedRead(JSON.stringify([organizationId, enabled]), load)
    return { state, retry, codes: state.status === 'ready' ? state.data : [] }
}
