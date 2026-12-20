import { useCallback, useState, type PropsWithChildren } from 'react'
import { Toast } from '@/components/Toast/Toast'
import { ToastContext } from '@/hooks/useToast'
import { useLanguage } from '@/hooks/useLanguage'
import { toastMessages } from '@/locales/toast'

export function ToastProvider({ children }: PropsWithChildren) {
    const { language } = useLanguage()
    const [active, show] = useState<string>()
    const [revision, setRevision] = useState(0)
    const saved = useCallback(() => setRevision(value => value + 1), [])
    const dismiss = useCallback((id: string) => show(current => (current === id ? undefined : current)), [])
    return (
        <ToastContext value={{ active, show, dismiss, saved }}>
            {children}
            {revision > 0 && (
                <Toast key={revision} severity="success">
                    {toastMessages[language].saved}
                </Toast>
            )}
        </ToastContext>
    )
}
