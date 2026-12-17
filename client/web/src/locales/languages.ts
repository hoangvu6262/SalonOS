export const languageNames = {
  vi: 'Tiếng Việt',
  en: 'English',
} as const

export type Language = keyof typeof languageNames
