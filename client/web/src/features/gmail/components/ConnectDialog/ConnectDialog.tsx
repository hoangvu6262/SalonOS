import type { z } from 'zod'
import { useId } from 'react'
import { Button, Stack, Typography } from '@mui/material'
import { useForm, Controller, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import type { Branch } from '@/api/access'
import { Modal } from '@/components/Modal/Modal'
import { DateField } from '@/components/DateField/DateField'
import { SelectField } from '@/components/SelectField/SelectField'
import { SearchSelectField } from '@/components/SearchSelectField/SearchSelectField'
import { connection, initialDate } from '@/features/gmail/schemas/connection'
import { gmailMessages } from '@/locales/gmail'
import { useLanguage } from '@/hooks/useLanguage'
type Props = {
    shared: boolean
    branches: Branch[]
    branchId: string | null
    busy: boolean
    error?: string
    close: () => void
    start: (branch: string | null, date: string) => void
}
export function ConnectDialog({ shared, branches, branchId, busy, error, close, start }: Props) {
    const t = gmailMessages[useLanguage().language]
    const id = useId()
    const {
        control,
        handleSubmit,
        formState: { errors },
    } = useForm<z.infer<typeof connection>>({
        resolver: zodResolver(connection),
        defaultValues: { scope: shared ? 'shared' : 'branch', branch: branchId, date: initialDate() },
    })
    const scope = useWatch({ control, name: 'scope' })
    return (
        <Modal
            open
            title={t.connect}
            closeLabel={t.close}
            onClose={close}
            busy={busy}
            actions={
                <>
                    <Button disabled={busy} onClick={close}>
                        {t.cancel}
                    </Button>
                    <Button disabled={busy} variant="contained" type="submit" form={id}>
                        {t.continue}
                    </Button>
                </>
            }
        >
            <Stack
                component="form"
                id={id}
                spacing={2}
                onSubmit={handleSubmit(v => start(v.scope === 'shared' ? null : v.branch, v.date))}
            >
                {shared && (
                    <Controller
                        control={control}
                        name="scope"
                        render={({ field }) => (
                            <SelectField
                                label={t.scope}
                                value={field.value}
                                onChange={field.onChange}
                                inputRef={field.ref}
                                options={[
                                    { id: 'shared', name: t.shared },
                                    { id: 'branch', name: t.branch },
                                ]}
                            />
                        )}
                    />
                )}
                {scope === 'branch' && (
                    <Controller
                        control={control}
                        name="branch"
                        render={({ field }) => (
                            <SearchSelectField
                                disabled={!shared}
                                label={t.branch}
                                options={branches}
                                value={field.value}
                                onChange={field.onChange}
                                inputRef={field.ref}
                                error={!!errors.branch}
                                helperText={errors.branch && t.choose}
                            />
                        )}
                    />
                )}
                <Controller
                    control={control}
                    name="date"
                    render={({ field }) => (
                        <DateField
                            label={t.date}
                            value={field.value}
                            onChange={field.onChange}
                            onBlur={field.onBlur}
                            inputRef={field.ref}
                            error={!!errors.date}
                            helperText={errors.date && t.invalid}
                        />
                    )}
                />
                <Typography variant="body2" color="text.secondary">
                    {t.consent}
                </Typography>
                {error && (
                    <Typography role="alert" color="error">
                        {error}
                    </Typography>
                )}
            </Stack>
        </Modal>
    )
}
