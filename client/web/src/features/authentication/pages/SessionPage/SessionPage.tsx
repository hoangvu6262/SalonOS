import { Toast } from '@/components/Toast/Toast'
import { Activity, lazy, Suspense } from 'react'
import { Button, CircularProgress, Stack, Typography } from '@mui/material'
import { LanguageSwitch } from '@/components/LanguageSwitch/LanguageSwitch'
import { useLanguage } from '@/hooks/useLanguage'
import { SalonBrand } from '@/components/SalonBrand/SalonBrand'
import { messages } from '@/locales/authentication'
import { useSession } from '@/hooks/useSession'
import '@/assets/scss/SessionPage.scss'
import { AcceptEmployeeInvitationPage } from '@/features/authentication/pages/AcceptEmployeeInvitationPage/AcceptEmployeeInvitationPage'

const AppShell = lazy(async () => {
    const module = await import('@/app/components/AppShell/AppShell')
    return { default: module.AppShell }
})
const SignInForm = lazy(() => import('@/features/authentication/components/SignInForm/SignInForm'))

export function SessionPage() {
    const { language } = useLanguage()
    const labels = messages[language]
    const { state, login, logout, restore } = useSession()
    const invitationToken = new URLSearchParams(window.location.search).get('token')

    if (window.location.pathname === '/accept-invitation' && invitationToken)
        return <AcceptEmployeeInvitationPage token={invitationToken} />

    if (state.status === 'authenticated')
        return (
            <>
                <Activity mode={state.blocked ? 'hidden' : 'visible'}>
                    <Suspense fallback={<CircularProgress aria-label={labels.checking} />}>
                        <AppShell
                            key={state.session.accountId}
                            session={state.session}
                            logout={logout}
                            restore={restore}
                            recoveryId={state.recoveryId}
                        />
                    </Suspense>
                </Activity>
                {state.blocked && (
                    <main className="session-page">
                        <Stack role="alert" spacing={2} alignItems="center">
                            <Typography>{labels.unavailable}</Typography>
                            <Button variant="outlined" onClick={() => void restore(true)}>
                                {labels.retry}
                            </Button>
                        </Stack>
                    </main>
                )}
            </>
        )

    return (
        <main className="session-page">
            <div className="session-panel">
                <div className="session-art">
                    <SalonBrand className="session-brand" />
                </div>
                <div className="session-content">
                    <div className="session-language">
                        <LanguageSwitch />
                    </div>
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
                            <Toast keepMessage severity="warning">
                                {labels[state.status]}
                            </Toast>
                            <Button
                                variant="outlined"
                                onClick={() => (state.status === 'logoutFailed' ? logout() : restore())}
                            >
                                {state.status === 'logoutFailed' ? labels.signOut : labels.retry}
                            </Button>
                        </Stack>
                    )}
                </div>
            </div>
        </main>
    )
}
