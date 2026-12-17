import { useLanguage } from '../hooks/useLanguage'
import { messages } from '../features/authentication/messages'

export function LanguageSwitch() {
  const { language, setLanguage } = useLanguage()
  return <div role="group" aria-label={messages[language].language}>
    {(['vi', 'en'] as const).map(code =>
      <button type="button" key={code} lang={code} aria-pressed={code === language}
        onClick={() => setLanguage(code)}>{code === 'vi' ? 'Tiếng Việt' : 'English'}</button>)}
  </div>
}
