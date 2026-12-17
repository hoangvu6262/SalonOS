import { payrollCodeMessages, type PayrollCodeMessage } from '@/locales/payrollCodes'
import { useLanguage } from '@/hooks/useLanguage'

export function usePayrollCodeCopy() {
    const { language } = useLanguage()
    return { language, t: (key: PayrollCodeMessage) => payrollCodeMessages[key][language] }
}
