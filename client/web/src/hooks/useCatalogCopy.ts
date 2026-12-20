import { useLanguage } from '@/hooks/useLanguage'
import { catalogMessages, type CatalogMessage } from '@/locales/catalogs'

export function useCatalogCopy() {
    const { language } = useLanguage()
    return { language, t: (key: CatalogMessage) => catalogMessages[key][language] }
}
