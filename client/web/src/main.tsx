import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { CssBaseline, StyledEngineProvider, ThemeProvider } from '@mui/material'
import { App } from './app/App'
import { system } from './constants/system'
import { theme } from './theme/theme'

const root = document.getElementById(system.rootElementId)
if (!root) throw new Error(system.rootElementRequired)

createRoot(root).render(
  <StrictMode>
    <StyledEngineProvider injectFirst>
      <ThemeProvider theme={theme}>
        <CssBaseline />
        <App />
      </ThemeProvider>
    </StyledEngineProvider>
  </StrictMode>,
)
