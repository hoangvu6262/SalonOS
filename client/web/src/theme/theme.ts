import { createTheme } from '@mui/material/styles'
import { enUS, viVN } from '@mui/material/locale'

const baseTheme = createTheme({
    palette: {
        primary: { main: '#789575', dark: '#536b51', contrastText: '#ffffff' },
        background: { default: '#f6f7ef', paper: '#ffffff' },
        text: { primary: '#343a31', secondary: '#687065' },
        divider: '#dfe3d7',
    },
    typography: {
        fontFamily: 'Inter, system-ui, sans-serif',
        button: { textTransform: 'none', fontWeight: 600 },
        h4: { fontWeight: 700, letterSpacing: '-0.025em' },
    },
    shape: { borderRadius: 12 },
    transitions: { duration: { shortest: 200 } },
    components: {
        MuiButton: {
            defaultProps: { disableElevation: true },
            styleOverrides: {
                root: {
                    borderRadius: 5,
                    transition: 'background-color 200ms ease, border-color 200ms ease, color 200ms ease',
                },
            },
        },
        MuiOutlinedInput: { styleOverrides: { root: { borderRadius: 5 } } },
        MuiCard: { styleOverrides: { root: { border: '1px solid #dfe3d7', boxShadow: 'none' } } },
        MuiPaper: { styleOverrides: { rounded: { borderRadius: 12 } } },
        MuiDialog: {
            styleOverrides: { paper: { border: '1px solid #dfe3d7', boxShadow: 'none' } },
        },
        MuiChip: { styleOverrides: { root: { borderRadius: 9999 } } },
        MuiTableCell: { styleOverrides: { root: { borderColor: '#dfe3d7' } } },
    },
})

export const themes = { vi: createTheme(baseTheme, viVN), en: createTheme(baseTheme, enUS) }
