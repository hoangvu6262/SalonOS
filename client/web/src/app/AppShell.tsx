import { useCallback, useEffect, useReducer, useRef, useState } from 'react'
import { Alert, Box, Button, Drawer, List, ListItemButton, NativeSelect, Paper, Stack,
  Typography, useMediaQuery, useTheme } from '@mui/material'
import { Controller, useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { HttpStatusCode, isAxiosError } from 'axios'
import { z } from 'zod'
import { LanguageSwitch } from '../components/LanguageSwitch'
import { system } from '../constants/system'
import { access, branches, type Access, type ShellProps } from '../features/access/accessApi'
import { available, can, grants } from '../features/access/capabilities'
import { labels } from '../features/access/labels'
import { useLanguage } from '../hooks/useLanguage'
import { useScopedRead } from '../hooks/useScopedRead'
import { permitted, routes } from '../routes/workspace'
import { RolesPage } from '../features/administration/RolesPage'
import { AssignmentsPage } from '../features/administration/AssignmentsPage'
import { FeaturesPage } from '../features/administration/FeaturesPage'
import './AppShell.scss'

const messages = {
  en: { organization: 'Organization', branch: 'Branch', pickOrg: 'Choose an organization',
    pickBranch: 'Choose a branch', emptyBranches: 'You have no assigned branches.',
    overview: 'Overview', roles: 'Roles & permissions', assignments: 'Role assignments',
    features: 'Features', navigation: 'Workspace navigation', menu: 'Menu',
    loading: 'Loading access…', error: 'Could not load this workspace.',
    retry: 'Try again', signOut: 'Sign out', actions: 'Available actions',
    noActions: 'You have no available actions in this scope.' },
  vi: { organization: 'Doanh nghiệp', branch: 'Chi nhánh', pickOrg: 'Chọn doanh nghiệp',
    pickBranch: 'Chọn chi nhánh', emptyBranches: 'Bạn chưa được phân vào chi nhánh nào.',
    overview: 'Tổng quan', roles: 'Vai trò và quyền', assignments: 'Phân quyền',
    features: 'Tính năng', navigation: 'Điều hướng không gian làm việc', menu: 'Menu',
    loading: 'Đang tải quyền truy cập…', error: 'Không thể tải không gian làm việc này.',
    retry: 'Thử lại', signOut: 'Đăng xuất', actions: 'Thao tác được phép',
    noActions: 'Bạn chưa có thao tác nào trong phạm vi này.' },
} as const

type Option = { id: string, name: string }

function ScopeSelect({ items, value, label, placeholder, onChange }: {
  items: Option[], value: string, label: string, placeholder: string, onChange: (value: string) => void
}) {
  const schema = z.object({ scope: z.string().refine(id => id === '' || items.some(item => item.id === id)) })
  const { control, handleSubmit } = useForm({ resolver: zodResolver(schema), values: { scope: value } })
  return <Controller control={control} name="scope" render={({ field }) =>
    <NativeSelect className="app-shell__select" value={field.value}
      onBlur={field.onBlur} inputRef={field.ref} inputProps={{ 'aria-label': label }}
      onChange={event => {
        field.onChange(event)
        void handleSubmit(({ scope }) => onChange(scope))()
      }}>
      {items.length !== 1 && <option value="">{placeholder}</option>}
      {items.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}
    </NativeSelect>} />
}

function resolved(items: Option[], preferred: string) {
  return items.length === 1 ? items[0].id : items.some(item => item.id === preferred) ? preferred : ''
}

export function AppShell(props: ShellProps) {
  const { language } = useLanguage()
  const copy = messages[language]
  const [preferred, setPreferred] = useState('')
  const organization = props.session.organizations.find(item => item.id === resolved(props.session.organizations, preferred))
  const selector = <ScopeSelect items={props.session.organizations} value={organization?.id ?? ''}
    label={copy.organization} placeholder={copy.pickOrg} onChange={setPreferred} />
  const identity = <>
    <Box className="app-shell__language"><LanguageSwitch /></Box>
    <Typography component="span" color="text.secondary">{props.session.email}</Typography>
    <Button onClick={props.logout}>{copy.signOut}</Button>
  </>
  return organization
    ? <OrganizationWorkspace key={JSON.stringify([organization.id, organization.memberId])} {...props} organization={organization}
      selector={selector} identity={identity} />
    : <main className="app-shell__main">
      <header className="app-shell__header">{selector}{identity}</header>
      <div className="app-shell__body"><Typography component="h1" variant="h4">{copy.pickOrg}</Typography></div>
    </main>
}

function OrganizationWorkspace({ organization, session, restore, selector, identity }: ShellProps & {
  organization: Option, selector: React.ReactNode, identity: React.ReactNode
}) {
  const { language } = useLanguage()
  const copy = messages[language]
  const orgId = organization.id
  const [preferred, setPreferred] = useState({ id: '', revision: 0 })
  const [refreshId, refresh] = useReducer((id: number) => id + 1, 0)
  const loadOrg = useCallback((signal: AbortSignal) =>
    Promise.all([branches(orgId, signal), access(orgId, null, signal)]), [orgId])
  const directory = useScopedRead(orgId, loadOrg, session, refreshId)
  const retryDirectory = directory.retry
  const rejectedBranch = useRef('')
  const checkedMissingOrganization = useRef(false)
  const data = directory.state.status === 'ready' ? directory.state.data : undefined
  const branchId = resolved(data?.[0] ?? [], preferred.id)
  const branchKey = JSON.stringify([orgId, branchId, preferred.revision])
  const loadBranch = useCallback((signal: AbortSignal) =>
    branchId ? access(orgId, branchId, signal) : Promise.resolve(undefined), [orgId, branchId])
  const branch = useScopedRead(branchKey, loadBranch, session, refreshId)
  const org = data?.[1]
  const recheck = useCallback(() => { void restore(true) }, [restore])

  const failure = directory.state.status === 'failed' ? directory.state.error :
    branch.state.status === 'failed' ? branch.state.error : undefined
  useEffect(() => {
    if (!isAxiosError(failure)) return
    if (failure.response?.status === HttpStatusCode.Unauthorized) recheck()
    if (failure.response?.status === HttpStatusCode.NotFound && directory.state.status === 'failed' &&
      !checkedMissingOrganization.current) {
      checkedMissingOrganization.current = true
      recheck()
    }
    if (failure.response?.status === HttpStatusCode.NotFound && branch.state.status === 'failed' &&
      branchId && rejectedBranch.current !== branchKey) {
      rejectedBranch.current = branchKey
      retryDirectory()
    }
  }, [failure, directory.state.status, branch.state.status, branchId, branchKey, recheck, retryDirectory])

  const [hash, setHash] = useState(() => window.location.hash)
  useEffect(() => {
    const sync = () => setHash(window.location.hash)
    window.addEventListener('hashchange', sync)
    return () => window.removeEventListener('hashchange', sync)
  }, [])
  const page = permitted(hash, org)
  useEffect(() => {
    if (org && hash && hash !== page) window.location.replace(page)
  }, [org, hash, page])
  const theme = useTheme()
  const desktop = useMediaQuery(theme.breakpoints.up('md'))
  const [drawerOpen, setDrawerOpen] = useState(false)
  const links = [
    { hash: routes.overview, name: copy.overview, shown: true },
    { hash: routes.roles, name: copy.roles, shown: can(org, grants.roles) },
    { hash: routes.assignments, name: copy.assignments, shown: can(org, grants.roles) },
    { hash: routes.features, name: copy.features, shown: can(org, grants.features) },
  ]
  const adminProps = org && { organizationId: orgId, organizationName: organization.name,
    organizationAccess: org, refresh, recheck }
  return <div className="app-shell">
    <Drawer variant={desktop ? 'permanent' : 'temporary'} open={desktop || drawerOpen}
      onClose={() => setDrawerOpen(false)} sx={desktop ? { width: '15rem', flexShrink: 0 } : undefined}>
      <nav className="app-shell__nav" aria-label={copy.navigation}>
        <Typography variant="h6" color="primary" fontWeight={700}>{system.applicationName}</Typography>
        <List>{links.filter(link => link.shown).map(link =>
          <ListItemButton key={link.hash} component="a" href={link.hash}
            aria-current={page === link.hash ? 'page' : undefined}
            onClick={() => { setHash(link.hash); setDrawerOpen(false) }}>{link.name}</ListItemButton>)}</List>
      </nav>
    </Drawer>
    <main className="app-shell__main">
      <header className="app-shell__header">
        {!desktop && <Button aria-expanded={drawerOpen} onClick={() => setDrawerOpen(true)}>{copy.menu}</Button>}
        {selector}
        {data && <ScopeSelect items={data[0]} value={branchId} label={copy.branch}
          placeholder={data[0].length ? copy.pickBranch : copy.emptyBranches}
          onChange={id => setPreferred(previous => ({ id, revision: previous.revision + 1 }))} />}
        {identity}
      </header>
      <div className="app-shell__body">
        {Boolean(failure) && <Alert severity="warning" action={<Button onClick={refresh}>{copy.retry}</Button>}>{copy.error}</Alert>}
        {!org && !failure && <Typography role="status">{copy.loading}</Typography>}
        {org && <div key={branchKey}>
          {page === routes.overview && <Overview org={org} branch={branch.state.status === 'ready' ? branch.state.data : undefined}
            branchPending={!!branchId && branch.state.status === 'loading'}
            prompt={!branchId ? data?.[0].length ? copy.pickBranch : copy.emptyBranches : undefined} />}
          {page === routes.roles && adminProps && <RolesPage {...adminProps} />}
          {page === routes.assignments && adminProps && <AssignmentsPage {...adminProps} />}
          {page === routes.features && adminProps && <FeaturesPage {...adminProps} />}
        </div>}
      </div>
    </main>
  </div>
}

function Overview({ org, branch, prompt, branchPending }: {
  org: Access, branch?: Access, prompt?: string, branchPending: boolean
}) {
  const { language } = useLanguage()
  const copy = messages[language]
  const groups = Object.entries(available(org, branch))
  return <Stack spacing={2}>
    <Typography variant="h4" component="h1">{copy.overview}</Typography>
    {prompt && <Alert severity="info">{prompt}</Alert>}
    {branchPending ? <Typography role="status">{copy.loading}</Typography> :
      groups.length ? <Paper variant="outlined" sx={{ p: 2 }}>
        <Typography component="h2" variant="h6">{copy.actions}</Typography>
        {groups.map(([feature, permissions]) => <Box key={feature} mt={2}>
          <Typography component="h3" fontWeight="medium">{labels[feature]?.[language]}</Typography>
          <ul className="app-shell__actions">{permissions.map(code => <li key={code}>{labels[code][language]}</li>)}</ul>
        </Box>)}
      </Paper> : <Typography>{copy.noActions}</Typography>}
  </Stack>
}
