import { NotificationBell } from '@/app/components/NotificationBell/NotificationBell'
import { Toast } from '@/components/Toast/Toast'
import { useCallback, useEffect, useReducer, useRef, useState } from 'react'
import {
    Avatar,
    Button,
    Chip,
    Drawer,
    IconButton,
    List,
    ListItemButton,
    ListItemIcon,
    Menu,
    MenuItem,
    Paper,
    Stack,
    Typography,
    useMediaQuery,
    useTheme,
} from '@mui/material'
import { Controller, useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { HttpStatusCode, isAxiosError } from 'axios'
import { z } from 'zod'
import { LanguageSwitch } from '@/components/LanguageSwitch/LanguageSwitch'
import MenuRounded from '@mui/icons-material/MenuRounded'
import DashboardOutlined from '@mui/icons-material/DashboardOutlined'
import AdminPanelSettingsOutlined from '@mui/icons-material/AdminPanelSettingsOutlined'
import GroupOutlined from '@mui/icons-material/GroupOutlined'
import PaymentsOutlined from '@mui/icons-material/PaymentsOutlined'
import BadgeOutlined from '@mui/icons-material/BadgeOutlined'
import CategoryOutlined from '@mui/icons-material/CategoryOutlined'
import MailOutline from '@mui/icons-material/MailOutline'
import { gmailReturnOrg, gmailReturnBranch } from '@/api/gmail'
import ContentCutOutlined from '@mui/icons-material/ContentCutOutlined'
import DateRangeOutlined from '@mui/icons-material/DateRangeOutlined'
import EventAvailableOutlined from '@mui/icons-material/EventAvailableOutlined'
import { AppointmentsPage } from '@/features/appointments/pages/AppointmentsPage/AppointmentsPage'
import { ServicesPage } from '@/features/services/pages/ServicesPage/ServicesPage'
import { WorkingSchedulePage } from '@/features/availability/pages/WorkingSchedulePage/WorkingSchedulePage'
import { GmailPage } from '@/features/gmail/pages/GmailPage/GmailPage'
import { gmailMessages } from '@/locales/gmail'
import { CustomersPage } from '@/features/customers/pages/CustomersPage/CustomersPage'
import { CatalogsPage } from '@/features/catalogs/pages/CatalogsPage/CatalogsPage'
import { PayrollCodesPage } from '@/features/payrollCodes/pages/PayrollCodesPage/PayrollCodesPage'
import { EmployeesPage } from '@/features/employees/pages/EmployeesPage/EmployeesPage'
import TuneRounded from '@mui/icons-material/TuneRounded'
import { SalonBrand } from '@/components/SalonBrand/SalonBrand'
import { SelectField } from '@/components/SelectField/SelectField'
import { access, branches, type Access } from '@/api/access'
import type { Session } from '@/api/session'
import { workspaceMessages } from '@/locales/workspace'
import { available, can, grants } from '@/features/access/utils/capabilities'
import { labels } from '@/locales/access'
import { useLanguage } from '@/hooks/useLanguage'
import { useScopedRead } from '@/hooks/useScopedRead'
import { permitted, routes } from '@/routes/workspace'
import { RolesPage } from '@/features/administration/pages/RolesPage/RolesPage'
import { AssignmentsPage } from '@/features/administration/pages/AssignmentsPage/AssignmentsPage'
import { FeaturesPage } from '@/features/administration/pages/FeaturesPage/FeaturesPage'
import '@/assets/scss/AppShell.scss'

export type ShellProps = {
    session: Session
    logout: () => Promise<void>
    restore: (wasSignedIn?: boolean) => Promise<void>
}

type Option = { id: string; name: string }

function ScopeSelect({
    items,
    value,
    label,
    placeholder,
    onChange,
}: {
    items: Option[]
    value: string
    label: string
    placeholder: string
    onChange: (value: string) => void
}) {
    const schema = z.object({ scope: z.string().refine(id => id === '' || items.some(item => item.id === id)) })
    const { control, handleSubmit } = useForm({ resolver: zodResolver(schema), values: { scope: value } })
    return (
        <Controller
            control={control}
            name="scope"
            render={({ field }) => (
                <SelectField
                    compact
                    label={label}
                    options={items}
                    value={field.value}
                    placeholder={items.length === 1 ? undefined : placeholder}
                    allowEmpty
                    disabled={items.length === 0}
                    name={field.name}
                    inputRef={field.ref}
                    onBlur={field.onBlur}
                    onChange={value => {
                        field.onChange(value)
                        void handleSubmit(({ scope }) => onChange(scope))()
                    }}
                />
            )}
        />
    )
}

function resolved(items: Option[], preferred: string) {
    return items.length === 1 ? items[0].id : items.some(item => item.id === preferred) ? preferred : ''
}

export function AppShell(props: ShellProps) {
    const { language } = useLanguage()
    const copy = workspaceMessages[language]
    const [preferred, setPreferred] = useState(gmailReturnOrg)
    const organization = props.session.organizations.find(
        item => item.id === resolved(props.session.organizations, preferred)
    )
    const selector = (
        <ScopeSelect
            items={props.session.organizations}
            value={organization?.id ?? ''}
            label={copy.organization}
            placeholder={copy.pickOrg}
            onChange={setPreferred}
        />
    )
    const identity = <WorkspaceAccount email={props.session.email} logout={props.logout} />
    return organization ? (
        <OrganizationWorkspace
            key={JSON.stringify([organization.id, organization.memberId])}
            {...props}
            organization={organization}
            selector={selector}
            identity={identity}
        />
    ) : (
        <main className="app-shell__main">
            <header className="app-shell__header">
                <div className="app-shell__scope">{selector}</div>
                {identity}
            </header>
            <div className="app-shell__body">
                <Typography className="app-shell__page-heading" component="h1" variant="h4">
                    {copy.pickOrg}
                </Typography>
            </div>
        </main>
    )
}

function OrganizationWorkspace({
    organization,
    session,
    restore,
    selector,
    identity,
}: ShellProps & { organization: Option; selector: React.ReactNode; identity: React.ReactNode }) {
    const { language } = useLanguage()
    const copy = workspaceMessages[language]
    const orgId = organization.id
    const [preferred, setPreferred] = useState(() => ({ id: gmailReturnBranch(orgId), revision: 0 }))
    const [refreshId, refresh] = useReducer((id: number) => id + 1, 0)
    const loadOrg = useCallback(
        (signal: AbortSignal) => Promise.all([branches(orgId, signal), access(orgId, null, signal)]),
        [orgId]
    )
    const directory = useScopedRead(orgId, loadOrg, session, refreshId)
    const retryDirectory = directory.retry
    const rejectedBranch = useRef('')
    const checkedMissingOrganization = useRef(false)
    const data = directory.state.status === 'ready' ? directory.state.data : undefined
    const branchId = resolved(data?.[0] ?? [], preferred.id)
    const branchKey = JSON.stringify([orgId, branchId, preferred.revision])
    const loadBranch = useCallback(
        (signal: AbortSignal) => (branchId ? access(orgId, branchId, signal) : Promise.resolve(undefined)),
        [orgId, branchId]
    )
    const branch = useScopedRead(branchKey, loadBranch, session, refreshId)
    const org = data?.[1]
    const recheck = useCallback(() => {
        void restore(true)
    }, [restore])

    const failure =
        directory.state.status === 'failed'
            ? directory.state.error
            : branch.state.status === 'failed'
              ? branch.state.error
              : undefined
    useEffect(() => {
        if (!isAxiosError(failure)) return
        if (failure.response?.status === HttpStatusCode.Unauthorized) recheck()
        if (
            failure.response?.status === HttpStatusCode.NotFound &&
            directory.state.status === 'failed' &&
            !checkedMissingOrganization.current
        ) {
            checkedMissingOrganization.current = true
            recheck()
        }
        if (
            failure.response?.status === HttpStatusCode.NotFound &&
            branch.state.status === 'failed' &&
            branchId &&
            rejectedBranch.current !== branchKey
        ) {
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
    const branchAccess = branch.state.status === 'ready' ? branch.state.data : undefined
    const waitingForBranch = !!branchId && branch.state.status === 'loading'
    const page = permitted(hash, org, branchAccess)
    const scrollRegion = useRef<HTMLDivElement>(null)
    useEffect(() => {
        scrollRegion.current?.scrollTo({ top: 0, left: 0 })
    }, [page, branchKey])
    useEffect(() => {
        if (
            (hash === routes.appointments ||
                hash === routes.services ||
                hash === routes.schedule ||
                hash === routes.gmail ||
                hash === routes.catalogs ||
                hash === routes.customers) &&
            waitingForBranch
        )
            return
        if (org && hash && hash !== page) window.location.replace(page)
    }, [org, hash, page, waitingForBranch])
    const theme = useTheme()
    const desktop = useMediaQuery(theme.breakpoints.up('md'))
    const [drawerOpen, setDrawerOpen] = useState(false)
    const links = [
        { hash: routes.overview, name: copy.overview, Icon: DashboardOutlined, shown: true },
        {
            hash: routes.appointments,
            name: copy.appointments,
            Icon: EventAvailableOutlined,
            shown: permitted(routes.appointments, org, branchAccess) === routes.appointments,
        },
        {
            hash: routes.customers,
            name: copy.customers,
            Icon: GroupOutlined,
            shown: permitted(routes.customers, org, branchAccess) === routes.customers,
        },
        {
            hash: routes.gmail,
            name: gmailMessages[language].title,
            Icon: MailOutline,
            shown: permitted(routes.gmail, org, branchAccess) === routes.gmail,
        },
        {
            hash: routes.catalogs,
            name: copy.catalogs,
            Icon: CategoryOutlined,
            shown: permitted(routes.catalogs, org, branchAccess) === routes.catalogs,
        },
        {
            hash: routes.services,
            name: labels.services[language],
            Icon: ContentCutOutlined,
            shown: permitted(routes.services, org, branchAccess) === routes.services,
        },
        {
            hash: routes.schedule,
            name: labels.availability[language],
            Icon: DateRangeOutlined,
            shown: permitted(routes.schedule, org, branchAccess) === routes.schedule,
        },
        { hash: routes.roles, name: copy.roles, Icon: AdminPanelSettingsOutlined, shown: can(org, grants.roles) },
        { hash: routes.assignments, name: copy.assignments, Icon: GroupOutlined, shown: can(org, grants.roles) },
        { hash: routes.features, name: copy.features, Icon: TuneRounded, shown: can(org, grants.features) },
        {
            hash: routes.payrollCodes,
            name: copy.payrollCodes,
            Icon: PaymentsOutlined,
            shown: can(org, grants.payrollCodes),
        },
        { hash: routes.employees, name: copy.employees, Icon: BadgeOutlined, shown: can(org, grants.employees) },
    ]
    const schedulingKey = JSON.stringify([branchKey, org, branchAccess])
    const selectedBranch = data?.[0].find(b => b.id === branchId)
    const adminProps = org && {
        organizationId: orgId,
        organizationName: organization.name,
        organizationAccess: org,
        refresh,
        recheck,
    }
    return (
        <div className="app-shell">
            <Drawer
                variant={desktop ? 'permanent' : 'temporary'}
                open={desktop || drawerOpen}
                onClose={() => setDrawerOpen(false)}
                className={desktop ? 'app-shell__drawer' : undefined}
            >
                <nav className="app-shell__nav" aria-label={copy.navigation}>
                    <SalonBrand className="app-shell__brand" />
                    <List disablePadding>
                        {links
                            .filter(link => link.shown)
                            .map(link => (
                                <ListItemButton
                                    key={link.hash}
                                    component="a"
                                    href={link.hash}
                                    aria-current={page === link.hash ? 'page' : undefined}
                                    onClick={() => {
                                        setHash(link.hash)
                                        setDrawerOpen(false)
                                    }}
                                >
                                    <ListItemIcon>
                                        <link.Icon fontSize="small" />
                                    </ListItemIcon>
                                    <span className="app-shell__nav-label">{link.name}</span>
                                </ListItemButton>
                            ))}
                    </List>
                </nav>
            </Drawer>
            <main className="app-shell__main">
                <header className="app-shell__header">
                    <div className="app-shell__scope">
                        {!desktop && (
                            <IconButton
                                aria-label={copy.menu}
                                aria-expanded={drawerOpen}
                                onClick={() => setDrawerOpen(true)}
                            >
                                <MenuRounded />
                            </IconButton>
                        )}
                        {selector}
                        {data && (
                            <>
                                <span className="app-shell__separator" aria-hidden="true">
                                    /
                                </span>
                                <ScopeSelect
                                    items={data[0]}
                                    value={branchId}
                                    label={copy.branch}
                                    placeholder={data[0].length ? copy.pickBranch : copy.emptyBranches}
                                    onChange={id => setPreferred(previous => ({ id, revision: previous.revision + 1 }))}
                                />
                            </>
                        )}
                    </div>
                    <div className="app-shell__account">
                        {can(branchId ? branchAccess : org, grants.notifications) && (
                            <NotificationBell
                                key={branchKey}
                                organizationId={orgId}
                                branchId={branchId || null}
                                canOpenGmail={permitted(routes.gmail, org, branchAccess) === routes.gmail}
                            />
                        )}
                        {identity}
                    </div>
                </header>
                <div className="app-shell__body" ref={scrollRegion}>
                    {Boolean(failure) && (
                        <Toast
                            event={failure}
                            severity="warning"
                            action={<Button onClick={refresh}>{copy.retry}</Button>}
                        >
                            {copy.error}
                        </Toast>
                    )}
                    {!org && !failure && <Typography role="status">{copy.loading}</Typography>}
                    {org && (
                        <div key={branchKey} className="app-shell__page">
                            {page === routes.overview && (
                                <Overview
                                    org={org}
                                    branch={branch.state.status === 'ready' ? branch.state.data : undefined}
                                    branchPending={!!branchId && branch.state.status === 'loading'}
                                    prompt={
                                        !branchId
                                            ? data?.[0].length
                                                ? copy.pickBranch
                                                : copy.emptyBranches
                                            : undefined
                                    }
                                />
                            )}
                            {page === routes.appointments &&
                                adminProps &&
                                !waitingForBranch &&
                                (selectedBranch && branchAccess ? (
                                    <AppointmentsPage
                                        key={schedulingKey}
                                        organizationId={orgId}
                                        branch={selectedBranch}
                                        access={branchAccess}
                                    />
                                ) : (
                                    <Typography>{copy.pickBranch}</Typography>
                                ))}
                            {page === routes.roles && adminProps && <RolesPage {...adminProps} />}
                            {page === routes.assignments && adminProps && <AssignmentsPage {...adminProps} />}
                            {page === routes.features && adminProps && <FeaturesPage {...adminProps} />}
                            {page === routes.payrollCodes && adminProps && <PayrollCodesPage {...adminProps} />}
                            {page === routes.employees && adminProps && <EmployeesPage {...adminProps} />}
                            {page === routes.customers && adminProps && branchAccess && branchId && (
                                <CustomersPage {...adminProps} access={branchAccess} branchId={branchId} />
                            )}
                            {page === routes.services && adminProps && !waitingForBranch && (
                                <ServicesPage
                                    key={schedulingKey}
                                    {...adminProps}
                                    branch={selectedBranch}
                                    access={branchAccess}
                                />
                            )}
                            {page === routes.schedule &&
                                adminProps &&
                                !waitingForBranch &&
                                (selectedBranch && branchAccess ? (
                                    <WorkingSchedulePage
                                        key={schedulingKey}
                                        {...adminProps}
                                        branch={selectedBranch}
                                        access={branchAccess}
                                    />
                                ) : (
                                    <Typography>{copy.pickBranch}</Typography>
                                ))}
                            {page === routes.gmail && adminProps && data && (
                                <GmailPage
                                    key={JSON.stringify([
                                        org?.organizationId,
                                        branchId,
                                        org?.permissions,
                                        branchAccess?.permissions,
                                        org?.enabledFeatures,
                                        branchAccess?.enabledFeatures,
                                    ])}
                                    branchAccess={branchAccess}
                                    {...adminProps}
                                    branches={data[0]}
                                    branchId={branchId || null}
                                />
                            )}
                            {page === routes.catalogs &&
                                adminProps &&
                                (!branchId || branchAccess || can(org, grants.catalogsManage)) && (
                                    <CatalogsPage {...adminProps} branchId={branchId || undefined} />
                                )}
                        </div>
                    )}
                </div>
            </main>
        </div>
    )
}

function WorkspaceAccount({ email, logout }: { email: string; logout: ShellProps['logout'] }) {
    const { language } = useLanguage()
    const copy = workspaceMessages[language]
    const [anchor, setAnchor] = useState<HTMLElement | null>(null)
    const initials = email
        .split('@')[0]
        .replace(/[^\p{L}\p{N}]/gu, '')
        .slice(0, 2)
        .toLocaleUpperCase(language)
    return (
        <div className="app-shell__account">
            <LanguageSwitch />
            <IconButton
                size="small"
                aria-label={copy.account}
                aria-haspopup="menu"
                aria-expanded={!!anchor}
                onClick={event => setAnchor(event.currentTarget)}
            >
                <Avatar className="app-shell__avatar" aria-hidden="true">
                    {initials}
                </Avatar>
            </IconButton>
            <Menu anchorEl={anchor} open={!!anchor} onClose={() => setAnchor(null)}>
                <li className="app-shell__email">
                    <Typography variant="body2" color="text.secondary">
                        {email}
                    </Typography>
                </li>
                <MenuItem
                    onClick={() => {
                        setAnchor(null)
                        void logout()
                    }}
                >
                    {copy.signOut}
                </MenuItem>
            </Menu>
        </div>
    )
}

function Overview({
    org,
    branch,
    prompt,
    branchPending,
}: {
    org: Access
    branch?: Access
    prompt?: string
    branchPending: boolean
}) {
    const { language } = useLanguage()
    const copy = workspaceMessages[language]
    const groups = Object.entries(available(org, branch))
    return (
        <Stack spacing={2}>
            <header className="app-shell__page-heading">
                <Typography className="app-shell__title" component="h1">
                    {copy.overview}
                </Typography>
            </header>
            {prompt && <Typography color="text.secondary">{prompt}</Typography>}
            {branchPending ? (
                <Typography role="status">{copy.loading}</Typography>
            ) : groups.length ? (
                <section aria-label={copy.actions}>
                    <Typography className="app-shell__subtitle" component="h2">
                        {copy.actions}
                    </Typography>
                    <div className="app-shell__overview">
                        {groups.map(([feature, permissions]) => (
                            <Paper
                                component="section"
                                className="app-shell__capability"
                                variant="outlined"
                                key={feature}
                            >
                                <Typography component="h3" fontWeight={650}>
                                    {labels[feature]?.[language]}
                                </Typography>
                                <ul className="app-shell__actions">
                                    {permissions.map(code => (
                                        <li key={code}>
                                            <Chip label={labels[code][language]} size="small" />
                                        </li>
                                    ))}
                                </ul>
                            </Paper>
                        ))}
                    </div>
                </section>
            ) : (
                <Typography>{copy.noActions}</Typography>
            )}
        </Stack>
    )
}
