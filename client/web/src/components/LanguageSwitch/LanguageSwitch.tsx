import { useLanguage } from '@/hooks/useLanguage'
import { messages } from '@/locales/authentication'
import { languageNames } from '@/locales/languages'
import '@/components/LanguageSwitch/LanguageSwitch.scss'

export function LanguageSwitch() {
    const { language, setLanguage } = useLanguage()
    return (
        <div className="language-switch" role="group" aria-label={messages[language].language}>
            {(['vi', 'en'] as const).map(code => (
                <button
                    className="language-switch__option"
                    type="button"
                    key={code}
                    lang={code}
                    aria-pressed={code === language}
                    onClick={() => setLanguage(code)}
                >
                    {languageNames[code]}
                </button>
            ))}
        </div>
    )
}
