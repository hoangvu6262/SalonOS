import { Toast } from '@/components/Toast/Toast'
import { useCallback, useId, useState } from 'react'
import { Button, CircularProgress, Stack, Typography } from '@mui/material'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { acceptEmployeeInvitation, readEmployeeInvitation } from '@/api/employeeInvitations'
import { InputField } from '@/components/InputField/InputField'
import { LanguageSwitch } from '@/components/LanguageSwitch/LanguageSwitch'
import { SalonBrand } from '@/components/SalonBrand/SalonBrand'
import { useLanguage } from '@/hooks/useLanguage'
import { useScopedRead } from '@/hooks/useScopedRead'
import '@/assets/scss/SessionPage.scss'

const copy = {
    en: {
        title: 'Set your password',
        hello: 'Welcome {name} to {organization}.',
        account: 'Account: {email}',
        password: 'Password',
        confirm: 'Confirm password',
        save: 'Activate account',
        mismatch: 'Passwords do not match.',
        invalid: 'Use 12 to 128 characters.',
        failed: 'This invitation is invalid or has expired.',
        accepted: 'Your account is ready. You can now sign in.',
        signIn: 'Go to sign in',
    },
    vi: {
        title: 'Đặt mật khẩu',
        hello: 'Chào mừng {name} đến {organization}.',
        account: 'Tài khoản: {email}',
        password: 'Mật khẩu',
        confirm: 'Nhập lại mật khẩu',
        save: 'Kích hoạt tài khoản',
        mismatch: 'Mật khẩu nhập lại không khớp.',
        invalid: 'Sử dụng từ 12 đến 128 ký tự.',
        failed: 'Lời mời không hợp lệ hoặc đã hết hạn.',
        accepted: 'Tài khoản đã sẵn sàng. Bạn có thể đăng nhập.',
        signIn: 'Đến trang đăng nhập',
    },
} as const
const schema = z
    .object({ password: z.string().min(12, 'invalid').max(128, 'invalid'), confirm: z.string() })
    .refine(value => value.password === value.confirm, { path: ['confirm'], message: 'mismatch' })

export function AcceptEmployeeInvitationPage({ token }: { token: string }) {
    const { language } = useLanguage()
    const t = copy[language]
    const formId = useId()
    const [pending, setPending] = useState(false)
    const [accepted, setAccepted] = useState(false)
    const [failed, setFailed] = useState(false)
    const load = useCallback((signal: AbortSignal) => readEmployeeInvitation(token, signal), [token])
    const invitation = useScopedRead(token, load)
    const form = useForm({ resolver: zodResolver(schema), defaultValues: { password: '', confirm: '' } })
    const submit = form.handleSubmit(async value => {
        setPending(true)
        setFailed(false)
        try {
            await acceptEmployeeInvitation(token, value.password)
            setAccepted(true)
        } catch {
            setFailed(true)
        } finally {
            setPending(false)
        }
    })
    const input = (name: 'password' | 'confirm', label: string) => {
        const { ref, ...field } = form.register(name)
        const message = form.formState.errors[name]?.message
        return (
            <InputField
                {...field}
                inputRef={ref}
                type="password"
                label={label}
                error={!!message}
                helperText={message === 'mismatch' ? t.mismatch : message ? t.invalid : undefined}
            />
        )
    }
    return (
        <main className="session-page">
            <div className="session-panel">
                <div className="session-art">
                    <SalonBrand className="session-brand" />
                </div>
                <div className="session-content">
                    <div className="session-language">
                        <LanguageSwitch />
                    </div>
                    {invitation.state.status === 'loading' && <CircularProgress />}
                    {invitation.state.status === 'failed' && (
                        <Stack spacing={2}>
                            <Toast keepMessage severity="error">
                                {t.failed}
                            </Toast>
                            <Button href="/">{t.signIn}</Button>
                        </Stack>
                    )}
                    {invitation.state.status === 'ready' && !accepted && (
                        <Stack id={formId} component="form" onSubmit={submit} spacing={2}>
                            <Typography variant="h4" component="h1">
                                {t.title}
                            </Typography>
                            <Typography>
                                {t.hello
                                    .replace('{name}', invitation.state.data.employeeName)
                                    .replace('{organization}', invitation.state.data.organizationName)}
                            </Typography>
                            <Typography color="text.secondary">
                                {t.account.replace('{email}', invitation.state.data.maskedEmail)}
                            </Typography>
                            {input('password', t.password)}
                            {input('confirm', t.confirm)}
                            {failed && <Toast severity="error">{t.failed}</Toast>}
                            <Button type="submit" variant="contained" disabled={pending}>
                                {t.save}
                            </Button>
                        </Stack>
                    )}
                    {accepted && (
                        <Stack spacing={2}>
                            <Toast keepMessage severity="success">
                                {t.accepted}
                            </Toast>
                            <Button href="/" variant="contained">
                                {t.signIn}
                            </Button>
                        </Stack>
                    )}
                </div>
            </div>
        </main>
    )
}
