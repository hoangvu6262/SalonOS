import { lazy, Suspense } from 'react'
import { CircularProgress } from '@mui/material'
import { system } from '../constants/system'
import { SessionPage } from '../features/authentication/SessionPage'

const StatusPage = lazy(() => import('./StatusPage'))

export function App() {
  if (window.location.pathname !== system.statusPath) return <SessionPage />

  return (
    <Suspense fallback={<CircularProgress />}>
      <StatusPage />
    </Suspense>
  )
}
