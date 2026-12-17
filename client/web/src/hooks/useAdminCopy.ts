import { useLanguage } from '@/hooks/useLanguage'
import { administrationMessages, type AdministrationMessage } from '@/locales/administration'

export function useAdminCopy() {
    const { language } = useLanguage()
    return { language, t: (key: AdministrationMessage) => administrationMessages[key][language] }
}
