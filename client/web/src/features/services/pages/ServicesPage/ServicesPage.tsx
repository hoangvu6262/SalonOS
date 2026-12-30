import StorefrontOutlined from '@mui/icons-material/StorefrontOutlined'
import CorporateFareOutlined from '@mui/icons-material/CorporateFareOutlined'
import { useCallback, useId, useState } from 'react'
import { Button, Chip, Stack, Tabs, Tab, Typography } from '@mui/material'
import AddRounded from '@mui/icons-material/AddRounded'
import { useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { readServices, type ServiceRow } from '@/api/services'
import type { Access, Branch } from '@/api/access'
import { branchEmployees } from '@/api/employees'
import { AdminTable } from '@/components/AdminTable/AdminTable'
import { Modal } from '@/components/Modal/Modal'
import { InputField } from '@/components/InputField/InputField'
import { can, grants } from '@/features/access/utils/capabilities'
import { AdminLoading, AdminReadFailure, WriteError } from '@/features/administration/components/AdminState/AdminState'
import type { AdminProps } from '@/features/administration/types/AdminProps'
import { ServiceEditor } from '@/features/services/components/ServiceEditor/ServiceEditor'
import { BufferEditor } from '@/features/services/components/BufferEditor/BufferEditor'
import { OfferingEditor } from '@/features/services/components/OfferingEditor/OfferingEditor'
import { searchSchema } from '@/features/services/schemas/service'
import { useAdminWrite } from '@/hooks/useAdminWrite'
import { useScopedRead } from '@/hooks/useScopedRead'
import { useLanguage } from '@/hooks/useLanguage'
import { servicesMessages } from '@/locales/services'
import { labels } from '@/locales/access'
import { branchDate } from '@/utils/branchDate'
import '@/assets/scss/Administration.scss'

type Props = AdminProps & { branch?: Branch; access?: Access }

export function ServicesPage(props: Props) {
    const { organizationId: org, organizationAccess, branch, access } = props
    const { language } = useLanguage()
    const t = servicesMessages[language]
    const mayReadOrg = can(organizationAccess, grants.servicesView)
    const [local, setLocal] = useState(!mayReadOrg)
    const branchId = local && branch ? branch.id : null
    const manage = local ? can(access, grants.servicesManageBranch) : can(organizationAccess, grants.servicesManage)
    const directory = manage && local && can(access, grants.employees)
    const day = branch ? branchDate(branch.timeZone) : ''
    const load = useCallback(
        (signal: AbortSignal) =>
            Promise.all([
                readServices(org, branchId, signal),
                directory && branchId ? branchEmployees(org, branchId, day, signal) : null,
            ]),
        [org, branchId, directory, day]
    )
    const { state, retry } = useScopedRead(JSON.stringify([org, branchId, day, directory]), load)
    const write = useAdminWrite(props)
    const formId = useId()
    const [editor, setEditor] = useState<'add' | 'buffer' | ServiceRow>()
    const { register, control } = useForm({ resolver: zodResolver(searchSchema), defaultValues: { search: '' } })
    const search = useWatch({ control, name: 'search' }).trim().toLowerCase()
    const { ref, ...input } = register('search')
    const row = typeof editor === 'object' ? editor : undefined
    function close() {
        setEditor(undefined)
        write.reset()
    }
    function reload() {
        close()
        retry()
    }
    const editorProps = { org, formId, submit: (save: () => Promise<unknown>) => void write.run(save, reload) }
    if (state.status === 'failed') return <AdminReadFailure {...props} retry={retry} error={state.error} />
    if (state.status !== 'ready') return <AdminLoading />
    const [data, staff] = state.data

    const items = data.items.filter(s => [s.name, s.code].some(v => v.toLowerCase().includes(search)))
    const buffer = data.branchBuffer ?? data.organizationBuffer
    const origin = data.branchBuffer == null ? t.organization : t.location
    return (
        <Stack spacing={2}>
            <header className="admin-heading app-shell__page-heading">
                <div>
                    <Typography className="app-shell__title" component="h1">
                        {labels.services[language]}
                    </Typography>
                    <Typography variant="body2" color="text.secondary">
                        {local ? branch?.name : props.organizationName}
                    </Typography>
                </div>
                {manage && !local && (
                    <Button variant="contained" startIcon={<AddRounded />} onClick={() => setEditor('add')}>
                        {t.add}
                    </Button>
                )}
            </header>
            <Tabs
                aria-label={labels.services[language]}
                value={local ? 'branch' : 'org'}
                onChange={(_, tab) => setLocal(tab === 'branch')}
            >
                {mayReadOrg && <Tab value="org" icon={<CorporateFareOutlined />} label={t.org} />}
                <Tab value="branch" icon={<StorefrontOutlined />} label={t.branch} disabled={!branch || !access} />
            </Tabs>
            {!branch && <Typography variant="body2">{t.pick}</Typography>}
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} alignItems={{ sm: 'center' }}>
                <InputField type="search" label={t.search} {...input} inputRef={ref} />
                <Stack flexShrink={0} direction="row" spacing={1} alignItems="center">
                    <Typography variant="body2">
                        {t.defaultBuffer} · {buffer} {t.minutes} ({origin})
                    </Typography>
                    {manage && <Button onClick={() => setEditor('buffer')}>{t.edit}</Button>}
                </Stack>
            </Stack>
            {items.length === 0 ? (
                <Typography>{t.empty}</Typography>
            ) : (
                <AdminTable
                    label={local ? t.branch : t.org}
                    rows={items}
                    rowKey={s => s.id}
                    columns={[
                        {
                            key: 'name',
                            label: t.name,
                            render: s => (
                                <Stack>
                                    <strong>{s.name}</strong>
                                    <Typography variant="caption">{s.code}</Typography>
                                </Stack>
                            ),
                        },
                        {
                            key: 'duration',
                            label: t.duration,
                            render: s => (
                                <>
                                    {s.offering?.durationMinutes ?? s.defaultMinutes ?? t.unknown}
                                    {local && (
                                        <Typography variant="body2" color="text.secondary">
                                            {s.offering?.durationMinutes == null ? t.organization : t.override}
                                        </Typography>
                                    )}
                                </>
                            ),
                        },
                        ...(local
                            ? [
                                  {
                                      key: 'buffer',
                                      label: t.buffer,
                                      render: (s: ServiceRow) => (
                                          <>
                                              {s.offering?.bufferMinutes ?? buffer}
                                              <Typography variant="body2" color="text.secondary">
                                                  {s.offering?.bufferMinutes == null ? origin : t.override}
                                              </Typography>
                                          </>
                                      ),
                                  },
                              ]
                            : []),
                        {
                            key: 'status',
                            label: t.state,
                            render: s => {
                                const enabled = s.isActive && (!local || s.offering?.enabled)
                                return (
                                    <Chip
                                        size="small"
                                        color={enabled ? 'success' : 'default'}
                                        label={enabled ? t.active : t.inactive}
                                    />
                                )
                            },
                        },
                        ...(manage
                            ? [
                                  {
                                      key: 'edit',
                                      label: t.actions,
                                      actions: true,
                                      render: (s: ServiceRow) => (
                                          <Button disabled={local && !s.isActive} onClick={() => setEditor(s)}>
                                              {t.edit}
                                          </Button>
                                      ),
                                  },
                              ]
                            : []),
                    ]}
                />
            )}
            {editor && manage && (
                <Modal
                    className={row && branchId ? 'offering-modal' : undefined}
                    open
                    onClose={close}
                    busy={write.pending}
                    closeLabel={t.close}
                    title={row?.name ?? (editor === 'add' ? t.add : t.defaultBuffer)}
                    actions={
                        <Button
                            type="submit"
                            variant="contained"
                            form={formId}
                            disabled={write.pending || write.reloadRequired}
                        >
                            {t.save}
                        </Button>
                    }
                >
                    <WriteError code={write.error} reload={!!write.reloadRequired} onReload={reload} />
                    {editor === 'buffer' ? (
                        <BufferEditor {...editorProps} branch={branchId} data={data} />
                    ) : row && branchId ? (
                        <OfferingEditor
                            {...editorProps}
                            employees={staff ?? null}
                            row={row}
                            branch={branchId}
                            buffer={buffer}
                        />
                    ) : (
                        <ServiceEditor {...editorProps} row={row} />
                    )}
                </Modal>
            )}
        </Stack>
    )
}
