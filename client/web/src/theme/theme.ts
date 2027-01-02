import { createTheme } from '@mui/material/styles'
import { enUS, viVN } from '@mui/material/locale'

const ink = '#202124'
const muted = '#626970'
const interactive = '#175cd3'
const border = '#e3e6eb'
const focusOutline = '2px solid ' + interactive
const surfaceBorder = '1px solid ' + border
const tabHeight = 44
const baseTheme = createTheme({
    palette: {
        primary: { main: '#6246d9', dark: '#5136c9', contrastText: '#ffffff' },
        background: { default: '#f8f9fb', paper: '#ffffff' },
        text: { primary: ink, secondary: muted },
        divider: border,
        warning: { main: '#a34705', contrastText: '#ffffff' },
        info: { main: '#075985', contrastText: '#ffffff' },
    },
    typography: {
        fontFamily: 'Inter, system-ui, sans-serif',
        button: { textTransform: 'none', fontWeight: 600 },
        h6: { fontSize: '1.25rem', fontWeight: 650 },
        h4: { fontSize: '1.625rem', fontWeight: 700, letterSpacing: '-0.025em' },
    },
    shape: { borderRadius: 12 },
    transitions: { duration: { shortest: 200 } },
    components: {
        MuiCssBaseline: {
            styleOverrides: {
                '@media (prefers-reduced-motion: reduce)': {
                    '*, *::before, *::after': {
                        transitionDuration: '0s !important',
                        animationDuration: '0s !important',
                        scrollBehavior: 'auto !important',
                    },
                },
            },
        },
        MuiDialogActions: { styleOverrides: { root: { padding: '12px 24px', flexWrap: 'wrap', gap: 8 } } },
        MuiTabs: {
            defaultProps: { variant: 'scrollable', scrollButtons: 'auto' },
            styleOverrides: {
                root: ({ theme }) => ({
                    minHeight: tabHeight,
                    borderBottom: surfaceBorder,
                    [theme.breakpoints.down('sm')]: {
                        // Keep a pair of tabs in view. Longer lists can still scroll.
                        '& .MuiTabs-list:has(> .MuiTab-root:nth-of-type(2):last-child) > .MuiTab-root': {
                            flexShrink: 1,
                            textWrap: 'balance',
                        },
                    },
                }),
                indicator: { height: 3, borderRadius: '3px 3px 0 0' },
            },
        },
        MuiTab: {
            defaultProps: { iconPosition: 'start' },
            styleOverrides: {
                root: ({ theme }) => ({
                    minHeight: tabHeight,
                    minWidth: 0,
                    padding: theme.spacing(1, 1.5),
                    textTransform: 'none',
                    fontWeight: 600,
                    fontSize: '0.875rem',
                    color: muted,
                    '& .MuiTab-icon': { fontSize: '1.125rem', marginRight: theme.spacing(1) },
                    '&:hover': { backgroundColor: theme.palette.action.hover },
                    '&.Mui-focusVisible': { outline: focusOutline, outlineOffset: -2 },
                    [theme.breakpoints.down('sm')]: {
                        fontSize: '0.8125rem',
                        paddingInline: theme.spacing(1),
                        '& .MuiTab-icon': { marginRight: theme.spacing(0.75) },
                    },
                }),
            },
        },
        MuiButton: {
            defaultProps: { disableElevation: true },
            styleOverrides: {
                root: {
                    borderRadius: 10,
                    transition: 'background-color 200ms ease, border-color 200ms ease, color 200ms ease',
                    '&.Mui-focusVisible': { outline: focusOutline, outlineOffset: 2 },
                },
                containedPrimary: { backgroundColor: ink, color: '#ffffff', '&:hover': { backgroundColor: '#090c1d' } },
                outlinedPrimary: {
                    borderColor: border,
                    color: ink,
                    '&:hover': { borderColor: '#d4d4d4', backgroundColor: '#f8f9fa' },
                },
                textPrimary: { color: interactive, '&:hover': { backgroundColor: '#f8f9fa' } },
            },
        },
        MuiIconButton: {
            styleOverrides: { root: { '&.Mui-focusVisible': { outline: focusOutline, outlineOffset: 2 } } },
        },
        MuiOutlinedInput: {
            styleOverrides: {
                root: {
                    borderRadius: 10,
                    backgroundColor: '#ffffff',
                    '& input::placeholder, & textarea::placeholder': { opacity: 1, color: muted },
                    '&.Mui-focused .MuiOutlinedInput-notchedOutline': { borderColor: interactive },
                },
            },
        },
        MuiCard: { styleOverrides: { root: { border: surfaceBorder, boxShadow: 'none' } } },
        MuiPaper: { styleOverrides: { rounded: { borderRadius: 12 } } },
        MuiDialog: { styleOverrides: { paper: { border: surfaceBorder, boxShadow: 'none' } } },
        MuiChip: { styleOverrides: { root: { borderRadius: 999 } } },
        MuiTableCell: { styleOverrides: { root: { borderColor: border } } },
    },
})

export const themes = { vi: createTheme(baseTheme, viVN), en: createTheme(baseTheme, enUS) }
