import { Toast } from '@/components/Toast/Toast'
import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { HttpStatusCode, isAxiosError } from 'axios'
import { Button, IconButton, InputAdornment, Stack, Typography } from '@mui/material'
import ArrowForwardRounded from '@mui/icons-material/ArrowForwardRounded'
import LockOutlined from '@mui/icons-material/LockOutlined'
import MailOutlineRounded from '@mui/icons-material/MailOutlineRounded'
import VisibilityOutlined from '@mui/icons-material/VisibilityOutlined'
import VisibilityOffOutlined from '@mui/icons-material/VisibilityOffOutlined'
import { InputField } from '@/components/InputField/InputField'
import type { Labels } from '@/locales/authentication'
import { signInSchema, type Credentials } from '@/features/authentication/schemas/signIn'

type Props = { labels: Labels; login: (credentials: Credentials) => Promise<void>; notice?: 'expired' }

export default function SignInForm({ labels, login, notice }: Props) {
    const [visible, setVisible] = useState(false)
    const [failure, setFailure] = useState<'denied' | 'limited' | 'unavailable'>()
    const {
        register,
        handleSubmit,
        formState: { errors, isSubmitting },
    } = useForm<Credentials>({ resolver: zodResolver(signInSchema) })
    const { ref: emailRef, ...email } = register('email')
    const { ref: passwordRef, ...password } = register('password')

    const submit = handleSubmit(async credentials => {
        setFailure(undefined)
        try {
            await login(credentials)
        } catch (error) {
            const status = isAxiosError(error) && error.response?.status
            setFailure(
                status === HttpStatusCode.Unauthorized
                    ? 'denied'
                    : status === HttpStatusCode.TooManyRequests
                      ? 'limited'
                      : 'unavailable'
            )
        }
    })

    return (
        <Stack component="form" onSubmit={submit} noValidate spacing={3}>
            <header>
                <Typography variant="h4" component="h1">
                    {labels.welcome}
                </Typography>
                <Typography color="text.secondary">{labels.intro}</Typography>
            </header>
            {(failure || notice) && (
                <Toast key={failure ?? notice} severity={failure ? 'error' : 'info'}>
                    {failure ? labels[failure] : notice && labels[notice]}
                </Toast>
            )}
            <InputField
                {...email}
                label={labels.email}
                size="medium"
                id="email"
                inputRef={emailRef}
                type="email"
                autoComplete="username"
                placeholder={labels.emailHint}
                error={!!errors.email}
                helperText={errors.email && labels.invalidEmail}
                slotProps={{
                    input: {
                        startAdornment: (
                            <InputAdornment position="start">
                                <MailOutlineRounded fontSize="small" />
                            </InputAdornment>
                        ),
                    },
                }}
            />
            <InputField
                {...password}
                label={labels.password}
                size="medium"
                id="password"
                inputRef={passwordRef}
                type={visible ? 'text' : 'password'}
                autoComplete="current-password"
                placeholder={labels.passwordHint}
                error={!!errors.password}
                helperText={errors.password && labels.requiredPassword}
                slotProps={{
                    input: {
                        startAdornment: (
                            <InputAdornment position="start">
                                <LockOutlined fontSize="small" />
                            </InputAdornment>
                        ),
                        endAdornment: (
                            <InputAdornment position="end">
                                <IconButton
                                    edge="end"
                                    onClick={() => setVisible(!visible)}
                                    aria-label={visible ? labels.hide : labels.show}
                                >
                                    {visible ? (
                                        <VisibilityOffOutlined fontSize="small" />
                                    ) : (
                                        <VisibilityOutlined fontSize="small" />
                                    )}
                                </IconButton>
                            </InputAdornment>
                        ),
                    },
                }}
            />
            <Button
                type="submit"
                variant="contained"
                disableElevation
                disabled={isSubmitting}
                endIcon={<ArrowForwardRounded />}
            >
                {isSubmitting ? labels.signingIn : labels.signIn}
            </Button>
            <Typography variant="body2" align="center" color="text.secondary">
                {labels.help}
            </Typography>
        </Stack>
    )
}
