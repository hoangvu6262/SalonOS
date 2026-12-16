import { lazy, Suspense, useEffect, useState } from 'react'
import { Alert, Button, CircularProgress, Stack, Typography } from '@mui/material'
import LogoutRounded from '@mui/icons-material/LogoutRounded'
import StorefrontOutlined from '@mui/icons-material/StorefrontOutlined'
import { system } from '../../constants/system'
import { messages, type Language } from './messages'
import { useSession } from './useSession'
import './SessionPage.scss'

const languageKey = 'salonos.language'
const SignInForm = lazy(() => import('./SignInForm'))

export function SessionPage() {
  const [language, setLanguage] = useState<Language>(() => localStorage.getItem(languageKey) === 'en' ? 'en' : 'vi')
  const labels = messages[language]
  const { state, login, logout, restore } = useSession()

  useEffect(() => {
    document.documentElement.lang = language
    localStorage.setItem(languageKey, language)
  }, [language])

  return (
    <main className="session-page">
      <div className="session-panel">
        <div className="session-art">
          <div className="session-brand">
            <svg viewBox="0 0 40 40" aria-hidden="true">
              <path d="M20 37C10 27 9 16 20 2c11 14 10 25 0 35ZM17 37C5 34 1 24 2 13c11 4 16 13 15 24Zm6 0c12-3 16-13 15-24-11 4-16 13-15 24Z" />
            </svg>
            {system.applicationName}
          </div>
        </div>
        <div className="session-content">
          <div className="session-language" role="group" aria-label={labels.language}>
            {(['vi', 'en'] as const).map((lang) => (
              <button key={lang} lang={lang} aria-pressed={lang === language} onClick={() => setLanguage(lang)}>
                {lang.toUpperCase()}
              </button>
            ))}
          </div>
          {state.status === 'anonymous' && (
            <Suspense fallback={<CircularProgress size="2rem" aria-label={labels.checking} />}>
              <SignInForm labels={labels} login={login} notice={state.notice} />
            </Suspense>
          )}
          {state.status === 'authenticated' && (
            <Stack spacing={3}>
              <header>
                <Typography variant="h4" component="h1">{labels.organizations}</Typography>
                <Typography color="text.secondary">{state.session.email}</Typography>
              </header>
              <Stack component="ul" spacing={1.5} className="session-organizations">
                {state.session.organizations.map(({ id, name }) => (
                  <li key={id}><StorefrontOutlined color="primary" />{name}</li>
                ))}
              </Stack>
              <Button variant="outlined" startIcon={<LogoutRounded />} onClick={logout}>{labels.signOut}</Button>
            </Stack>
          )}
          {(state.status === 'checking' || state.status === 'signingOut') && (
            <Stack alignItems="center" spacing={2} role="status">
              <CircularProgress size="2rem" />
              <Typography>{labels[state.status]}</Typography>
            </Stack>
          )}
          {(state.status === 'unavailable' || state.status === 'logoutFailed') && (
            <Stack spacing={2}>
              <Alert severity="warning">{labels[state.status]}</Alert>
              <Button variant="outlined" onClick={() => state.status === 'logoutFailed' ? logout() : restore()}>
                {state.status === 'logoutFailed' ? labels.signOut : labels.retry}
              </Button>
            </Stack>
          )}
        </div>
      </div>
    </main>
  )
}
