import { createTheme } from '@mui/material/styles'
import { enUS, viVN } from '@mui/material/locale'

const baseTheme = createTheme({
    palette: {
        primary: { main: '#6647f0', dark: '#5136c9', contrastText: '#ffffff' },
        background: { default: '#ffffff', paper: '#ffffff' },
        text: { primary: '#202020', secondary: '#646464' },
        divider: '#e8e8e8',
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
                    borderRadius: 9999,
                    transition: 'background-color 200ms ease, border-color 200ms ease, color 200ms ease',
                    '&.Mui-focusVisible': { outline: '2px solid #0091ff', outlineOffset: 2 },
                },
                containedPrimary: {
                    backgroundColor: '#202020',
                    color: '#ffffff',
                    '&:hover': { backgroundColor: '#090c1d' },
                },
                outlinedPrimary: {
                    borderColor: '#e8e8e8',
                    color: '#202020',
                    '&:hover': { borderColor: '#d4d4d4', backgroundColor: '#f8f9fa' },
                },
                textPrimary: {
                    color: '#0091ff',
                    '&:hover': { backgroundColor: '#f8f9fa' },
                },
            },
        },
        MuiIconButton: {
            styleOverrides: {
                root: { '&.Mui-focusVisible': { outline: '2px solid #0091ff', outlineOffset: 2 } },
            },
        },
        MuiOutlinedInput: {
            styleOverrides: {
                root: {
                    borderRadius: 9,
                    '&.Mui-focused .MuiOutlinedInput-notchedOutline': { borderColor: '#0091ff' },
                },
            },
        },
        MuiCard: { styleOverrides: { root: { border: '1px solid #e8e8e8', boxShadow: 'none' } } },
        MuiPaper: { styleOverrides: { rounded: { borderRadius: 12 } } },
        MuiDialog: {
            styleOverrides: { paper: { border: '1px solid #e8e8e8', boxShadow: 'none' } },
        },
        MuiChip: { styleOverrides: { root: { borderRadius: 9999 } } },
        MuiTableCell: { styleOverrides: { root: { borderColor: '#e8e8e8' } } },
    },
})

export const themes = { vi: createTheme(baseTheme, viVN), en: createTheme(baseTheme, enUS) }
