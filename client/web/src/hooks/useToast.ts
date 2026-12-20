import { createContext, useContext } from 'react'

type ToastController = { active?: string; show: (id: string) => void; dismiss: (id: string) => void; saved: () => void }

export const ToastContext = createContext<ToastController | null>(null)

export function useToast() {
    const toast = useContext(ToastContext)
    if (!toast) throw new Error('ToastProvider is required')
    return toast
}
