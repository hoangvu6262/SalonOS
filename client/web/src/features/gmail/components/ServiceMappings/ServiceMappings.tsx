import { Controller, useFieldArray, useFormContext, useWatch } from 'react-hook-form'
import { Alert, Button, Divider, Stack, Typography } from '@mui/material'
import type { RoutingView } from '@/api/gmail'
import type { RoutingEdit } from '@/features/gmail/schemas/routing'
import { SelectField } from '@/components/SelectField/SelectField'
import { SearchSelectField } from '@/components/SearchSelectField/SearchSelectField'
import { InputField } from '@/components/InputField/InputField'
import { gmailMessages } from '@/locales/gmail'
import { useLanguage } from '@/hooks/useLanguage'

export function ServiceMappings({ view, index }: { view: RoutingView; index: number }) {
    const t = gmailMessages[useLanguage().language]
    const {
        control,
        setValue,
        formState: { errors },
    } = useFormContext<RoutingEdit>()
    const name = `sources.${index}.services` as const
    const { fields, append, remove } = useFieldArray({ control, name })
    const mappings = useWatch({ control, name })
    const optionsFor = (i: number) => view.serviceOptions?.[mappings?.[i]?.branchId ?? ''] ?? []
    const changeBranch = (i: number, branchId: string) => {
        setValue(`${name}.${i}.branchId`, branchId, { shouldDirty: true })
        setValue(`${name}.${i}.serviceIds`, [], { shouldDirty: true, shouldValidate: true })
    }
    const issue = errors.sources?.[index]?.services
    return (
        <>
            <Divider />
            <Typography variant="subtitle2">{t.serviceMappings}</Typography>
            {fields.map((row, i) => {
                const options = optionsFor(i)
                const stale = mappings?.[i]?.serviceIds.some(id => !options.some(option => option.id === id))
                return (
                    <Stack key={row.id} spacing={1}>
                        <Controller
                            name={`${name}.${i}.branchId`}
                            control={control}
                            render={({ field, fieldState }) => (
                                <SelectField
                                    label={t.branch}
                                    value={field.value ?? ''}
                                    options={view.branches}
                                    inputRef={field.ref}
                                    placeholder={t.selectOption}
                                    onChange={id => changeBranch(i, id)}
                                    error={fieldState.invalid}
                                    helperText={fieldState.invalid ? t.required : undefined}
                                />
                            )}
                        />
                        <Controller
                            name={`${name}.${i}.label`}
                            control={control}
                            render={({ field, fieldState }) => (
                                <InputField
                                    label={t.external}
                                    value={field.value ?? ''}
                                    inputRef={field.ref}
                                    onChange={field.onChange}
                                    error={fieldState.invalid}
                                    helperText={fieldState.invalid ? t.required : undefined}
                                />
                            )}
                        />
                        <Controller
                            name={`${name}.${i}.serviceIds`}
                            control={control}
                            render={({ field, fieldState }) => (
                                <SearchSelectField
                                    multiple
                                    label={t.targets}
                                    value={field.value ?? []}
                                    inputRef={field.ref}
                                    options={options}
                                    onChange={field.onChange}
                                    error={fieldState.invalid || stale}
                                    helperText={fieldState.invalid || stale ? t.missingService : undefined}
                                />
                            )}
                        />
                        <Button color="error" onClick={() => remove(i)}>
                            {t.remove}
                        </Button>
                    </Stack>
                )
            })}
            {(issue?.root || issue?.message) && <Alert severity="error">{t.duplicate}</Alert>}
            <Stack alignItems="start">
                <Button
                    onClick={() =>
                        append({
                            branchId: view.branches.length === 1 ? view.branches[0].id : '',
                            label: '',
                            serviceIds: [],
                        })
                    }
                >
                    {t.addServiceMapping}
                </Button>
            </Stack>
        </>
    )
}
