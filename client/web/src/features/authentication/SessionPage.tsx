import { lazy, Suspense } from 'react'
import { Alert, Button, CircularProgress, Stack, Typography } from '@mui/material'
import { AppShell } from '../../app/AppShell'
import { LanguageSwitch } from '../../components/LanguageSwitch'
import { useLanguage } from '../../hooks/useLanguage'
import { system } from '../../constants/system'
import { messages } from './messages'
import { useSession } from './useSession'
import './SessionPage.scss'

const SignInForm = lazy(() => import('./SignInForm'))

export function SessionPage() {
  const { language } = useLanguage()
  const labels = messages[language]
  const { state, login, logout, restore } = useSession()

  if (state.status === 'authenticated') return <AppShell key={state.session.accountId}
    session={state.session} logout={logout} restore={restore} />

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
          <div className="session-language"><LanguageSwitch /></div>
          {state.status === 'anonymous' && (
            <Suspense fallback={<CircularProgress size="2rem" aria-label={labels.checking} />}>
              <SignInForm labels={labels} login={login} notice={state.notice} />
            </Suspense>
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
