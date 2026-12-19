import { useLanguage } from '@/hooks/useLanguage'
import { employeeMessages, type EmployeeMessage } from '@/locales/employees'

export function useEmployeeCopy() {
    const { language } = useLanguage()
    return { t: (key: EmployeeMessage) => employeeMessages[language][key] }
}
