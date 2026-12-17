import { useState, useEffect, type PropsWithChildren } from 'react'
import { ThemeProvider } from '@mui/material'
import type { Language } from '@/locales/languages'
import { LanguageContext } from '@/hooks/useLanguage'
import { themes } from '@/theme/theme'

const languageKey = 'salonos.language'
export function LanguageProvider({ children }: PropsWithChildren) {
    const [language, setLanguage] = useState<Language>(() => (localStorage.getItem(languageKey) === 'en' ? 'en' : 'vi'))
    useEffect(() => {
        document.documentElement.lang = language
        localStorage.setItem(languageKey, language)
    }, [language])
    return (
        <LanguageContext value={{ language, setLanguage }}>
            <ThemeProvider theme={themes[language]}>{children}</ThemeProvider>
        </LanguageContext>
    )
}
