import { CurrencyField } from '@/components/CurrencyField/CurrencyField'
import { Toast } from '@/components/Toast/Toast'
import { useId } from 'react'
import { Button, Stack } from '@mui/material'
import { Controller, useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { saveCatalogEntry, type CatalogKind, type CatalogRow } from '@/api/catalogs'
import { Modal } from '@/components/Modal/Modal'
import { InputField } from '@/components/InputField/InputField'
import { LanguageSwitch } from '@/components/LanguageSwitch/LanguageSwitch'
import type { AdminProps } from '@/features/administration/types/AdminProps'
import { catalogSchema, toCatalogInput, zeroFee, type CatalogForm } from '@/features/catalogs/schemas/catalogForms'
import { useAdminWrite } from '@/hooks/useAdminWrite'
import { useCatalogCopy } from '@/hooks/useCatalogCopy'
import { catalogError, catalogMessages, type CatalogMessage } from '@/locales/catalogs'

type Props = AdminProps & {
    kind: CatalogKind
    item?: CatalogRow
    reloading: boolean
    reload: () => void
    onClose: () => void
}

export function CatalogEditor({ kind, item, reloading, reload, onClose, ...props }: Props) {
    const { t } = useCatalogCopy()
    const write = useAdminWrite(props)
    const id = useId()
    const source = item && 'fixedFee' in item ? item : undefined
    const form = useForm<CatalogForm>({
        resolver: zodResolver(catalogSchema),
        defaultValues: {
            kind,
            name: item?.name ?? '',
            note: item?.note ?? '',
            percentage: item?.percentage ?? '',
            fixedFee: source?.fixedFee ?? '',
            currency: source?.currency ?? '',
        },
    })
    const [fixedFee, currency] = useWatch({ control: form.control, name: ['fixedFee', 'currency'] })
    const blocked = write.pending || reloading || !!write.reloadRequired
    const title = kind === 'paymentMethods' ? (item ? 'editPayment' : 'addPayment') : item ? 'editSource' : 'addSource'
    function field(name: 'name' | 'percentage' | 'note' | 'fixedFee' | 'currency') {
        const local = form.getFieldState(name, form.formState).error?.message
        const server = write.fieldErrors?.[name]?.[0]
        const disabled = name === 'currency' && zeroFee(fixedFee)
        const message = disabled
            ? undefined
            : local && Object.hasOwn(catalogMessages, local)
              ? t(local as CatalogMessage)
              : server
                ? t(catalogError(server))
                : undefined
        if (name === 'currency')
            return (
                <Controller
                    control={form.control}
                    name="currency"
                    render={({ field }) => (
                        <CurrencyField
                            value={field.value}
                            inputRef={field.ref}
                            onBlur={field.onBlur}
                            onChange={field.onChange}
                            label={t(name)}
                            disabled={disabled || blocked}
                            helperText={message}
                        />
                    )}
                />
            )
        const { ref, ...input } = form.register(name)
        return (
            <InputField
                currency={name === 'fixedFee' && !zeroFee(fixedFee) ? currency : undefined}
                {...input}
                inputRef={ref}
                label={t(name)}
                error={!!message}
                helperText={message}
                disabled={disabled}
                multiline={name === 'note'}
                autoFocus={name === 'name'}
                slotProps={{
                    htmlInput: { inputMode: name === 'percentage' || name === 'fixedFee' ? 'decimal' : undefined },
                }}
            />
        )
    }
    const submit = form.handleSubmit(data => {
        if (blocked) return
        return write.run(
            () => saveCatalogEntry(props.organizationId, toCatalogInput(data), item),
            () => {
                onClose()
                reload()
            }
        )
    })
    return (
        <Modal
            open
            title={t(title)}
            closeLabel={t('close')}
            busy={write.pending}
            onClose={onClose}
            headerActions={<LanguageSwitch />}
            actions={
                <>
                    <Button onClick={onClose} disabled={write.pending}>
                        {t('cancel')}
                    </Button>
                    <Button type="submit" form={id} variant="contained" disabled={blocked}>
                        {t('save')}
                    </Button>
                </>
            }
        >
            <Stack component="form" id={id} spacing={2} noValidate onSubmit={submit}>
                {field('name')}
                {kind === 'customerSources' && (
                    <div className="admin-form__fields">
                        {field('fixedFee')}
                        {field('currency')}
                    </div>
                )}
                {field('percentage')}
                {field('note')}
                {write.error && !Object.keys(write.fieldErrors ?? {}).some(name => name in form.getValues()) && (
                    <Toast
                        severity="error"
                        action={
                            write.reloadRequired && (
                                <Button
                                    autoFocus
                                    disabled={reloading}
                                    onClick={() => {
                                        reload()
                                        write.reset()
                                    }}
                                >
                                    {t('retry')}
                                </Button>
                            )
                        }
                    >
                        {t(catalogError(write.error))}
                    </Toast>
                )}
            </Stack>
        </Modal>
    )
}
