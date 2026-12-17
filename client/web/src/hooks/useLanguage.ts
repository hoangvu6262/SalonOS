import { createContext, useContext } from 'react'
import type { Language } from '../features/authentication/messages'

export const LanguageContext = createContext<{
  language: Language
  setLanguage: (next: Language) => void
} | null>(null)
export function useLanguage() {
  const value = useContext(LanguageContext)
  if (!value) throw new Error('LanguageProvider is required')
  return value
}
