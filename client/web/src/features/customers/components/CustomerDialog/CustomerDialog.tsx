import type { z } from 'zod'
import { useState, useCallback, useRef, useEffect } from 'react'
import { Button, Dialog, DialogContent, DialogActions, DialogTitle, Stack, Typography } from '@mui/material'
import { HttpStatusCode, isAxiosError } from 'axios'
import { Controller, useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import type { Access } from '@/api/access'
import type { CustomerApi, Match } from '@/api/customers'
import { listCatalog } from '@/api/catalogs'
import { SearchSelectField } from '@/components/SearchSelectField/SearchSelectField'
import { InputField } from '@/components/InputField/InputField'
import { Toast } from '@/components/Toast/Toast'
import { can, grants } from '@/features/access/utils/capabilities'
import { customerForm } from '@/features/customers/schemas/customerForm'
import { useLanguage } from '@/hooks/useLanguage'
import { useScopedRead } from '@/hooks/useScopedRead'
import { customers } from '@/locales/customers'

type Props = { access: Access; api: CustomerApi; close: () => void; saved: () => void }
export function CustomerDialog({ access, api, close, saved }: Props) {
    const t = customers[useLanguage().language]
    const view = can(access, grants.customersView)
    const sources = can(access, grants.catalogsView)
    const employees = access.enabledFeatures.includes('employees')
    const [match, setMatch] = useState<Match>()
    const [error, setError] = useState<'failed' | 'duplicate' | 'changed'>()
    const active = useRef<AbortController | null>(null)
    useEffect(() => () => active.current?.abort(), [])
    const options = useCallback(
        async (signal: AbortSignal) => {
            const [source, staff] = await Promise.allSettled([
                sources
                    ? listCatalog(access.organizationId, 'customerSources', { branchId: access.branchId! }, '', signal)
                    : Promise.resolve([]),
                employees ? api.employees(signal) : Promise.resolve([]),
            ])
            return {
                sources: source.status === 'fulfilled' ? source.value : [],
                staff:
                    staff.status === 'fulfilled'
                        ? staff.value.map(e => ({ id: e.id, name: e.fullName + ' · ' + e.code }))
                        : [],
                failed: source.status === 'rejected' || staff.status === 'rejected',
            }
        },
        [sources, access, employees, api]
    )
    const { state } = useScopedRead(JSON.stringify([access.organizationId, access.branchId]), options)
    const data = state.status === 'ready' ? state.data : null
    const {
        control,
        handleSubmit,
        formState: { isSubmitting: busy },
    } = useForm({
        resolver: zodResolver(customerForm),
        defaultValues: { fullName: '', phone: '', email: '', acquisitionSourceId: null, responsibleEmployeeIds: [] },
    })
    const submit = async (v: z.infer<typeof customerForm>) => {
        const controller = new AbortController()
        active.current = controller
        const { signal } = controller
        setError(undefined)
        setMatch(undefined)
        const contacts = { phone: v.phone || null, email: v.email || null }
        async function preview() {
            const result = await api.match(contacts, signal)
            if (result.outcome === 'none') return false
            setMatch(result)
            return true
        }
        try {
            if (view && (await preview())) return
            if (signal.aborted) return
            await api.create({ ...v, ...contacts }, signal)
            if (!signal.aborted) saved()
        } catch (e) {
            if (signal.aborted) return
            if (isAxiosError(e) && e.response?.status === HttpStatusCode.Conflict) {
                setError('duplicate')
                if (view && (await preview().catch(() => false))) setError(undefined)
            } else setError(isAxiosError(e) && e.response?.data?.error?.fieldErrors ? 'changed' : 'failed')
        }
    }
    return (
        <Dialog open fullWidth onClose={busy ? undefined : close}>
            <form onSubmit={event => void handleSubmit(submit)(event)} noValidate>
                <DialogTitle>{t.add}</DialogTitle>
                <DialogContent>
                    <Stack spacing={2}>
                        {(['fullName', 'phone', 'email'] as const).map(name => (
                            <Controller
                                key={name}
                                name={name}
                                control={control}
                                render={({ field: { ref, onChange, ...field }, fieldState }) => (
                                    <InputField
                                        {...field}
                                        inputRef={ref}
                                        label={name === 'fullName' ? t.name : t[name]}
                                        disabled={busy}
                                        onChange={e => {
                                            onChange(e)
                                            setMatch(undefined)
                                            setError(undefined)
                                        }}
                                        error={!!fieldState.error}
                                        helperText={fieldState.error && t[fieldState.error.message as keyof typeof t]}
                                    />
                                )}
                            />
                        ))}
                        {sources && (
                            <Controller
                                name="acquisitionSourceId"
                                control={control}
                                render={({ field }) => (
                                    <SearchSelectField
                                        label={t.source}
                                        disabled={busy}
                                        loading={!data}
                                        options={data?.sources ?? []}
                                        value={field.value}
                                        onChange={field.onChange}
                                        onBlur={field.onBlur}
                                        inputRef={field.ref}
                                    />
                                )}
                            />
                        )}
                        {employees && (
                            <Controller
                                name="responsibleEmployeeIds"
                                control={control}
                                render={({ field }) => (
                                    <SearchSelectField
                                        multiple
                                        label={t.staff}
                                        disabled={busy}
                                        loading={!data}
                                        options={data?.staff ?? []}
                                        value={field.value}
                                        onChange={field.onChange}
                                        onBlur={field.onBlur}
                                        inputRef={field.ref}
                                    />
                                )}
                            />
                        )}
                        {data?.failed && <Typography>{t.unavailable}</Typography>}
                        {match && match.outcome !== 'none' && (
                            <Stack role="status">
                                <Typography fontWeight="bold">{t[match.outcome]}</Typography>
                                {match.matches.map(m => (
                                    <Typography key={m.id}>
                                        {[m.code, m.fullName, m.phone, m.email].filter(Boolean).join(' · ')}
                                    </Typography>
                                ))}
                            </Stack>
                        )}
                        {error && (
                            <Toast severity="error" keepMessage>
                                {t[error]}
                            </Toast>
                        )}
                    </Stack>
                </DialogContent>
                <DialogActions>
                    <Button disabled={busy} onClick={close}>
                        {t.close}
                    </Button>
                    <Button disabled={busy} variant="contained" type="submit">
                        {t.save}
                    </Button>
                </DialogActions>
            </form>
        </Dialog>
    )
}
