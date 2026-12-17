import { createTheme } from '@mui/material/styles'
import { enUS, viVN } from '@mui/material/locale'

const baseTheme = createTheme({
  palette: {
    primary: { main: '#176b59' },
    background: { default: '#f4f7f6', paper: '#ffffff' },
  },
  typography: { fontFamily: 'Inter, system-ui, sans-serif' },
  shape: { borderRadius: 12 },
})

export const themes = { vi: createTheme(baseTheme, viVN), en: createTheme(baseTheme, enUS) }
