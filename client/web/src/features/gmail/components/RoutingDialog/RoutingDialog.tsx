import { useCallback, useEffect, useId, useRef, useState } from 'react'
import { Alert, Button, Chip, Divider, FormControlLabel, Paper, Stack, Switch, Typography } from '@mui/material'
import { Controller, useFieldArray, useForm, useFormContext, FormProvider, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { isAxiosError } from 'axios'
import { readRouting, saveRouting, type RoutingMailbox, type RoutingView } from '@/api/gmail'
import { Modal } from '@/components/Modal/Modal'
import { SelectField } from '@/components/SelectField/SelectField'
import { SearchSelectField } from '@/components/SearchSelectField/SearchSelectField'
import { InputField } from '@/components/InputField/InputField'
import { ServiceMappings } from '@/features/gmail/components/ServiceMappings/ServiceMappings'
import { routing, type RoutingEdit } from '@/features/gmail/schemas/routing'
import { useScopedRead } from '@/hooks/useScopedRead'
import { useLanguage } from '@/hooks/useLanguage'
import { gmailMessages } from '@/locales/gmail'
import './RoutingDialog.scss'

type Props = { org: string; row: RoutingMailbox; branch: string; close: () => void; saved: () => void }

export function RoutingDialog(props: Props) {
    const { org, row, close } = props
    const t = gmailMessages[useLanguage().language]
    const load = useCallback((signal: AbortSignal) => readRouting(org, row, signal), [org, row])
    const { state, retry } = useScopedRead(JSON.stringify([org, row.id, row.branchId]), load)
    if (state.status === 'ready')
        return <Editor key={state.data.edit.version} {...props} view={state.data} reload={retry} />
    return (
        <Modal
            open
            title={t.routing}
            closeLabel={t.close}
            onClose={close}
            actions={<Button onClick={close}>{t.cancel}</Button>}
        >
            {state.status === 'failed' ? (
                <Alert severity="error" action={<Button onClick={retry}>{t.retry}</Button>}>
                    {t.error}
                </Alert>
            ) : (
                t.loadingRouting
            )}
        </Modal>
    )
}

function Editor({ org, row, branch, view, close, saved, reload }: Props & { view: RoutingView; reload: () => void }) {
    const t = gmailMessages[useLanguage().language]
    const formId = useId()
    const form = useForm<RoutingEdit>({ resolver: zodResolver(routing), defaultValues: view.edit })
    const {
        control,
        handleSubmit,
        formState: { errors, isDirty, isSubmitting },
    } = form
    const sources = useFieldArray({ control, name: 'sources' })
    const [problem, setProblem] = useState<'error' | 'conflict'>()
    const active = useRef<AbortController | null>(null)
    useEffect(() => () => active.current?.abort(), [])
    async function submit(edit: RoutingEdit) {
        const request = new AbortController()
        active.current = request
        setProblem(undefined)
        try {
            await saveRouting(org, row, edit, request.signal)
            if (!request.signal.aborted) saved()
        } catch (error) {
            if (!request.signal.aborted)
                setProblem(isAxiosError(error) && error.response?.status === 409 ? 'conflict' : 'error')
        }
    }
    return (
        <Modal
            open
            size="wide"
            title={t.routing}
            closeLabel={t.close}
            onClose={close}
            busy={isSubmitting}
            actions={
                <>
                    <Button disabled={isSubmitting} onClick={close}>
                        {t.cancel}
                    </Button>
                    <Button
                        form={formId}
                        type="submit"
                        variant="contained"
                        disabled={isSubmitting || !isDirty || !view.canSelectSources || problem === 'conflict'}
                    >
                        {t.save}
                    </Button>
                </>
            }
        >
            <FormProvider {...form}>
                <Stack component="form" id={formId} spacing={2} onSubmit={event => void handleSubmit(submit)(event)}>
                    <Typography color="text.secondary">
                        {row.email} · {branch}
                    </Typography>
                    <Typography variant="h6">{t.sources}</Typography>
                    {!view.canSelectSources ? (
                        <Alert severity="warning">{t.noAccess}</Alert>
                    ) : (
                        !view.customerSources.length && <Alert severity="info">{t.noCatalog}</Alert>
                    )}
                    {view.providers.map(provider => {
                        const index = sources.fields.findIndex(s => s.provider === provider.code)
                        return (
                            <Paper key={provider.code} variant="outlined">
                                <Stack spacing={2} p={2}>
                                    <Stack direction="row" justifyContent="space-between" alignItems="center">
                                        <Typography variant="subtitle1">{provider.name}</Typography>
                                        {!provider.available ? (
                                            <Chip label={t.unavailable} size="small" />
                                        ) : (
                                            index >= 0 && (
                                                <Controller
                                                    control={control}
                                                    name={`sources.${index}.enabled`}
                                                    render={({ field }) => (
                                                        <FormControlLabel
                                                            label={t.enabledSource}
                                                            control={
                                                                <Switch
                                                                    checked={field.value}
                                                                    onChange={(_, value) => field.onChange(value)}
                                                                    inputRef={field.ref}
                                                                />
                                                            }
                                                        />
                                                    )}
                                                />
                                            )
                                        )}
                                    </Stack>
                                    {provider.available && !provider.productionVerified && (
                                        <Alert severity="info">{t.pending}</Alert>
                                    )}
                                    {provider.available &&
                                        view.canSelectSources &&
                                        (index < 0 ? (
                                            <SelectField
                                                label={t.source}
                                                placeholder={t.selectOption}
                                                disabled={!view.customerSources.length}
                                                options={view.customerSources}
                                                value=""
                                                onChange={customerSourceId =>
                                                    sources.append({
                                                        provider: provider.code,
                                                        customerSourceId,
                                                        enabled: false,
                                                        branches: [],
                                                        staff: [],
                                                    })
                                                }
                                            />
                                        ) : (
                                            <Mappings key={sources.fields[index].id} view={view} index={index} />
                                        ))}
                                </Stack>
                            </Paper>
                        )
                    })}
                    {errors.sources && <Alert severity="error">{t.invalidRouting}</Alert>}
                    {problem && (
                        <Alert
                            severity="warning"
                            action={problem === 'conflict' ? <Button onClick={reload}>{t.reload}</Button> : undefined}
                        >
                            {t[problem]}
                        </Alert>
                    )}
                </Stack>
            </FormProvider>
        </Modal>
    )
}

function Mappings({ view, index }: { view: RoutingView; index: number }) {
    const t = gmailMessages[useLanguage().language]
    const {
        control,
        formState: { errors },
    } = useFormContext<RoutingEdit>()
    const prefix = `sources.${index}` as const
    const branches = useFieldArray({ control, name: `${prefix}.branches` })
    const staff = useFieldArray({ control, name: `${prefix}.staff` })
    const source = useWatch({ control, name: `${prefix}.customerSourceId` })
    const issues = errors.sources?.[index]
    return (
        <>
            <Controller
                control={control}
                name={`${prefix}.customerSourceId`}
                render={({ field }) => (
                    <SelectField
                        label={t.source}
                        placeholder={t.selectOption}
                        options={view.customerSources}
                        value={field.value}
                        onChange={field.onChange}
                        inputRef={field.ref}
                    />
                )}
            />
            {!view.customerSources.some(c => c.id === source) && <Alert severity="warning">{t.inactive}</Alert>}
            <Divider />
            <Typography variant="subtitle2">{t.mappings}</Typography>
            {branches.fields.map((field, i) => (
                <Stack key={field.id} spacing={1}>
                    <Controller
                        control={control}
                        name={`${prefix}.branches.${i}.branchId`}
                        render={({ field, fieldState }) => (
                            <SelectField
                                label={t.branch}
                                placeholder={t.selectOption}
                                options={view.branches}
                                value={field.value}
                                onChange={field.onChange}
                                inputRef={field.ref}
                                error={fieldState.invalid}
                                helperText={fieldState.invalid ? t.required : undefined}
                            />
                        )}
                    />
                    <div className="gmail-routing__mapping">
                        {(['storeId', 'salonName', 'address'] as const).map(key => (
                            <Controller
                                key={key}
                                control={control}
                                name={`${prefix}.branches.${i}.${key}`}
                                render={({ field, fieldState }) => (
                                    <InputField
                                        label={key === 'storeId' ? t.store : key === 'salonName' ? t.salon : t.address}
                                        value={field.value ?? ''}
                                        onChange={field.onChange}
                                        inputRef={field.ref}
                                        error={fieldState.invalid}
                                        helperText={fieldState.invalid ? t.identifier : undefined}
                                    />
                                )}
                            />
                        ))}
                        <Button color="error" onClick={() => branches.remove(i)}>
                            {t.remove}
                        </Button>
                    </div>
                </Stack>
            ))}
            <Stack alignItems="start">
                <Button
                    onClick={() =>
                        branches.append({
                            branchId: view.branches.length === 1 ? view.branches[0].id : '',
                            storeId: null,
                            salonName: null,
                            address: null,
                        })
                    }
                >
                    {t.addMapping}
                </Button>
            </Stack>
            <Divider />
            <Typography variant="subtitle2">{t.staff}</Typography>
            {!view.canSelectEmployees ? (
                <Typography color="text.secondary">{t.noStaff}</Typography>
            ) : (
                <>
                    {staff.fields.map((field, i) => (
                        <div key={field.id} className="gmail-routing__alias">
                            <Controller
                                control={control}
                                name={`${prefix}.staff.${i}.employeeId`}
                                render={({ field, fieldState }) => (
                                    <SearchSelectField
                                        label={t.employee}
                                        options={view.employees}
                                        value={field.value || null}
                                        onChange={id => field.onChange(id ?? '')}
                                        inputRef={field.ref}
                                        error={fieldState.invalid}
                                        helperText={
                                            fieldState.invalid
                                                ? t.required
                                                : field.value && !view.employees.some(e => e.id === field.value)
                                                  ? t.missingEmployee
                                                  : undefined
                                        }
                                    />
                                )}
                            />
                            <Controller
                                control={control}
                                name={`${prefix}.staff.${i}.alias`}
                                render={({ field, fieldState }) => (
                                    <InputField
                                        label={t.alias}
                                        value={field.value}
                                        inputRef={field.ref}
                                        onChange={field.onChange}
                                        error={fieldState.invalid}
                                        helperText={fieldState.invalid ? t.required : undefined}
                                    />
                                )}
                            />
                            <Button color="error" onClick={() => staff.remove(i)}>
                                {t.remove}
                            </Button>
                        </div>
                    ))}
                    <Stack alignItems="start">
                        <Button
                            disabled={!view.employees.length}
                            onClick={() => staff.append({ employeeId: '', alias: '' })}
                        >
                            {t.addStaff}
                        </Button>
                    </Stack>
                </>
            )}
            {view.canSelectServices && <ServiceMappings view={view} index={index} />}
            {(issues?.branches?.root || issues?.staff?.root || issues?.branches?.message || issues?.staff?.message) && (
                <Alert severity="error">{t.duplicate}</Alert>
            )}
        </>
    )
}
