import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { CssBaseline, StyledEngineProvider } from '@mui/material'
import { ToastProvider } from '@/app/providers/ToastProvider/ToastProvider'
import { App } from '@/app/App'
import { system } from '@/constants/system'
import { LanguageProvider } from '@/app/providers/LanguageProvider/LanguageProvider'

const root = document.getElementById(system.rootElementId)
if (!root) throw new Error(system.rootElementRequired)

createRoot(root).render(
    <StrictMode>
        <StyledEngineProvider injectFirst>
            <LanguageProvider>
                <CssBaseline />
                <ToastProvider>
                    <App />
                </ToastProvider>
            </LanguageProvider>
        </StyledEngineProvider>
    </StrictMode>
)
