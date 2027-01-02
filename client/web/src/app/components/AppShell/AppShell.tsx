import { NotificationBell } from '@/app/components/NotificationBell/NotificationBell'
import { Toast } from '@/components/Toast/Toast'
import { Activity, useCallback, useEffect, useReducer, useRef, useState } from 'react'
import {
    Avatar,
    Button,
    Dialog,
    DialogTitle,
    DialogContent,
    DialogActions,
    Divider,
    Drawer,
    IconButton,
    List,
    ListItemButton,
    ListItemIcon,
    ListSubheader,
    Menu,
    MenuItem,
    Typography,
    useMediaQuery,
    useTheme,
} from '@mui/material'
import { Controller, useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { HttpStatusCode, isAxiosError } from 'axios'
import { z } from 'zod'
import { DailyShifts } from '@/features/availability/components/DailyShifts/DailyShifts'
import { branchDate } from '@/utils/branchDate'
import { languageNames } from '@/locales/languages'
import { LanguageSwitch } from '@/components/LanguageSwitch/LanguageSwitch'
import VpnKeyOutlined from '@mui/icons-material/VpnKeyOutlined'
import LogoutRounded from '@mui/icons-material/LogoutRounded'
import LanguageRounded from '@mui/icons-material/LanguageRounded'
import ChevronRightRounded from '@mui/icons-material/ChevronRightRounded'
import CheckRounded from '@mui/icons-material/CheckRounded'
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
    recoveryId?: number
    logout: () => Promise<void>
    restore: (wasSignedIn?: boolean) => Promise<void>
}

type SystemLink = { hash: string; name: string; Icon: typeof MailOutline }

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
    recoveryId = 0,
    restore,
    selector,
    logout,
}: ShellProps & { organization: Option; selector: React.ReactNode }) {
    const { language } = useLanguage()
    const copy = workspaceMessages[language]
    const orgId = organization.id
    const [preferred, setPreferred] = useState(() => ({ id: gmailReturnBranch(orgId), revision: 0 }))
    const [refreshId, refresh] = useReducer((id: number) => id + 1, 0)
    const loadOrg = useCallback(
        async (signal: AbortSignal) => {
            const [items, org] = await Promise.all([branches(orgId, signal), access(orgId, null, signal)])
            return { items, org, recoveryId }
        },
        [orgId, recoveryId]
    )
    const directory = useScopedRead(orgId, loadOrg, session, refreshId)
    const retryDirectory = directory.retry
    const rejectedBranch = useRef('')
    const checkedMissingOrganization = useRef(false)
    const data = directory.state.status === 'ready' ? directory.state.data : undefined
    const branchId = resolved(data?.items ?? [], preferred.id)
    const branchKey = JSON.stringify([orgId, branchId, preferred.revision])
    const loadBranch = useCallback(
        async (signal: AbortSignal) => ({
            access: branchId ? await access(orgId, branchId, signal) : undefined,
            recoveryId,
        }),
        [orgId, branchId, recoveryId]
    )
    const branch = useScopedRead(branchKey, loadBranch, session, refreshId)
    const org = data?.org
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
    const branchSnapshot = branch.state.status === 'ready' ? branch.state.data : undefined
    const branchAccess = branchSnapshot?.access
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
    const desktop = useMediaQuery(theme.breakpoints.up('lg'))
    const [drawerOpen, setDrawerOpen] = useState(false)
    const navigation = [
        {
            title: copy.operations,
            links: [
                { hash: routes.overview, name: copy.overview, Icon: DashboardOutlined },
                { hash: routes.appointments, name: copy.appointments, Icon: EventAvailableOutlined },
                { hash: routes.customers, name: copy.customers, Icon: GroupOutlined },
            ],
        },
        {
            title: copy.management,
            links: [
                { hash: routes.services, name: labels.services[language], Icon: ContentCutOutlined },
                { hash: routes.employees, name: copy.employees, Icon: BadgeOutlined },
                { hash: routes.schedule, name: labels.availability[language], Icon: DateRangeOutlined },
                { hash: routes.catalogs, name: copy.catalogs, Icon: CategoryOutlined },
            ],
        },
        {
            title: copy.finance,
            links: [{ hash: routes.payrollCodes, name: copy.payrollCodes, Icon: PaymentsOutlined }],
        },
    ].map(group => ({
        ...group,
        links: group.links.filter(link => permitted(link.hash, org, branchAccess) === link.hash),
    }))
    const systemLinks = [
        { hash: routes.gmail, name: gmailMessages[language].title, Icon: MailOutline },
        { hash: routes.roles, name: copy.roles, Icon: AdminPanelSettingsOutlined },
        { hash: routes.assignments, name: copy.assignments, Icon: GroupOutlined },
        { hash: routes.features, name: copy.features, Icon: TuneRounded },
    ].filter(link => permitted(link.hash, org, branchAccess) === link.hash)
    const links = navigation.flatMap(group => group.links)
    const hasAgenda = links.some(link => link.hash === routes.appointments)
    const hasSchedule = links.some(link => link.hash === routes.schedule)
    const shortcuts = links.filter(link => {
        if (link.hash === routes.overview || link.hash === routes.appointments || link.hash === routes.schedule)
            return false
        return (
            !hasAgenda ||
            link.hash === routes.customers ||
            link.hash === routes.services ||
            link.hash === routes.employees
        )
    })
    const customerAction = can(branchAccess, grants.customersView) ? grants.customersView : grants.customersAdd
    const schedulingKey = JSON.stringify([branchKey, org, branchAccess])
    const selectedBranch = data?.items.find(b => b.id === branchId)
    const adminProps = org && {
        organizationId: orgId,
        organizationName: organization.name,
        organizationAccess: org,
        refresh,
        recheck,
    }
    const today = selectedBranch && branchDate(selectedBranch.timeZone)
    const content = (
        <div className="app-shell">
            <Drawer
                variant={desktop ? 'permanent' : 'temporary'}
                open={desktop || drawerOpen}
                onClose={() => setDrawerOpen(false)}
                className={desktop ? 'app-shell__drawer' : undefined}
            >
                <nav className="app-shell__nav" aria-label={copy.navigation}>
                    <SalonBrand className="app-shell__brand" />
                    {navigation.map(
                        group =>
                            group.links.length > 0 && (
                                <section key={group.title}>
                                    <h2>{group.title}</h2>
                                    <List component="div" disablePadding>
                                        {group.links.map(link => (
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
                                </section>
                            )
                    )}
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
                                    items={data.items}
                                    value={branchId}
                                    label={copy.branch}
                                    placeholder={data.items.length ? copy.pickBranch : copy.emptyBranches}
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
                        <WorkspaceAccount
                            email={session.email}
                            logout={logout}
                            org={org}
                            branch={branchAccess}
                            organizationName={organization.name}
                            systemLinks={systemLinks}
                            page={page}
                        />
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
                        <div key={schedulingKey} className="app-shell__page">
                            {page === routes.overview && (
                                <>
                                    <header className="app-shell__page-heading">
                                        <Typography component="h1" className="app-shell__title">
                                            {copy.overview}
                                        </Typography>
                                        {today && (
                                            <Typography variant="body2" color="text.secondary">
                                                {new Intl.DateTimeFormat(language, {
                                                    dateStyle: 'full',
                                                    timeZone: 'UTC',
                                                }).format(new Date(today))}{' '}
                                                · {selectedBranch?.name}
                                            </Typography>
                                        )}
                                    </header>
                                    {waitingForBranch ? (
                                        <Typography role="status">{copy.loading}</Typography>
                                    ) : (
                                        <>
                                            {!branchId && (
                                                <p>{data?.items.length ? copy.pickBranch : copy.emptyBranches}</p>
                                            )}
                                            <div className="app-shell__overview" key={schedulingKey}>
                                                {selectedBranch && branchAccess && hasAgenda && (
                                                    <AppointmentsPage
                                                        overview
                                                        refreshToken={session}
                                                        organizationId={orgId}
                                                        branch={selectedBranch}
                                                        access={branchAccess}
                                                    />
                                                )}
                                                {selectedBranch && branchAccess && today && hasSchedule && (
                                                    <DailyShifts
                                                        organizationId={orgId}
                                                        branchId={branchId}
                                                        today={today}
                                                        refreshToken={session}
                                                    />
                                                )}
                                            </div>
                                            {shortcuts.length > 0 ? (
                                                <section className="app-shell__shortcuts">
                                                    <h2>{copy.shortcuts}</h2>
                                                    <div>
                                                        {shortcuts.map(link => (
                                                            <Button
                                                                key={link.hash}
                                                                variant="outlined"
                                                                onClick={() => {
                                                                    window.location.hash = link.hash
                                                                }}
                                                                startIcon={<link.Icon />}
                                                                endIcon={<ChevronRightRounded />}
                                                            >
                                                                {link.hash === routes.customers
                                                                    ? labels[customerAction][language]
                                                                    : link.name}
                                                            </Button>
                                                        ))}
                                                    </div>
                                                </section>
                                            ) : (
                                                !hasAgenda &&
                                                !hasSchedule &&
                                                branchId &&
                                                !failure && (
                                                    <p>{systemLinks.length ? copy.settingsHint : copy.noActions}</p>
                                                )
                                            )}
                                        </>
                                    )}
                                </>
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
                                    branches={data.items}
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
    // Keep drafts hidden until both access snapshots belong to the restored session.
    const verifying =
        recoveryId > 0 &&
        ((data && data.recoveryId !== recoveryId) ||
            (branchId && branch.state.status !== 'failed' && branchSnapshot?.recoveryId !== recoveryId))
    return (
        <>
            {verifying && <Typography role="status">{copy.loading}</Typography>}
            <Activity mode={verifying ? 'hidden' : 'visible'}>{content}</Activity>
        </>
    )
}

function WorkspaceAccount({
    email,
    logout,
    org,
    branch,
    systemLinks = [],
    page,
    organizationName,
}: {
    systemLinks?: SystemLink[]
    page?: string
    organizationName?: string
    email: string
    logout: ShellProps['logout']
    org?: Access
    branch?: Access
}) {
    const { language, setLanguage } = useLanguage()
    const compact = useMediaQuery(useTheme().breakpoints.down('sm'))
    const nextLanguage = language === 'vi' ? 'en' : 'vi'
    const [showAccess, setShowAccess] = useState(false)
    const groups = org ? Object.entries(available(org, branch)) : []
    const copy = workspaceMessages[language]
    const [anchor, setAnchor] = useState<HTMLElement | null>(null)
    const closeMenu = () => setAnchor(null)
    const [localPart] = email.split('@')
    const initials = localPart
        .replace(/[^\p{L}\p{N}]/gu, '')
        .slice(0, 2)
        .toLocaleUpperCase(language)
    return (
        <div className="app-shell__account">
            {!compact && <LanguageSwitch />}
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
            <Menu
                anchorEl={anchor}
                open={!!anchor}
                onClose={closeMenu}
                anchorOrigin={{ vertical: 'bottom', horizontal: 'right' }}
                transformOrigin={{ vertical: 'top', horizontal: 'right' }}
                slotProps={{ paper: { className: 'account-menu', elevation: 0 }, list: { 'aria-label': copy.account } }}
            >
                <ListSubheader disableSticky className="account-menu__identity">
                    <Avatar aria-hidden="true">{initials}</Avatar>
                    <div>
                        <strong>{organizationName ?? copy.account}</strong>
                        <span>
                            {localPart}
                            <wbr />
                            {email.slice(localPart.length)}
                        </span>
                    </div>
                </ListSubheader>
                <Divider />
                {compact && (
                    <MenuItem
                        lang={nextLanguage}
                        onClick={() => {
                            setLanguage(nextLanguage)
                            closeMenu()
                        }}
                    >
                        <ListItemIcon>
                            <LanguageRounded />
                        </ListItemIcon>
                        {languageNames[nextLanguage]}
                    </MenuItem>
                )}
                {org && (
                    <MenuItem
                        onClick={() => {
                            closeMenu()
                            setShowAccess(true)
                        }}
                    >
                        <ListItemIcon>
                            <VpnKeyOutlined />
                        </ListItemIcon>
                        {copy.actions}
                    </MenuItem>
                )}
                {systemLinks.length > 0 && (
                    <ListSubheader className="account-menu__section" disableSticky>
                        {copy.system}
                    </ListSubheader>
                )}
                {systemLinks.map(({ hash, name, Icon }) => (
                    <MenuItem
                        key={hash}
                        component="a"
                        href={hash}
                        onClick={closeMenu}
                        selected={page === hash}
                        aria-current={page === hash ? 'page' : undefined}
                    >
                        <ListItemIcon>
                            <Icon />
                        </ListItemIcon>
                        {name}
                        {page === hash && <CheckRounded className="account-menu__check" />}
                    </MenuItem>
                ))}
                {(org || compact) && <Divider />}
                <MenuItem
                    className="account-menu__logout"
                    onClick={() => {
                        closeMenu()
                        void logout()
                    }}
                >
                    <ListItemIcon>
                        <LogoutRounded />
                    </ListItemIcon>
                    {copy.signOut}
                </MenuItem>
            </Menu>
            {org && (
                <Dialog open={showAccess} onClose={() => setShowAccess(false)} fullWidth>
                    <DialogTitle>{copy.actions}</DialogTitle>
                    <DialogContent dividers>
                        {groups.length
                            ? groups.map(([feature, permissions]) => (
                                  <section key={feature}>
                                      <Typography component="h3" fontWeight={650}>
                                          {labels[feature]?.[language]}
                                      </Typography>
                                      <ul>
                                          {permissions.map(code => (
                                              <li key={code}>{labels[code][language]}</li>
                                          ))}
                                      </ul>
                                  </section>
                              ))
                            : copy.noActions}
                    </DialogContent>
                    <DialogActions>
                        <Button onClick={() => setShowAccess(false)}>{copy.close}</Button>
                    </DialogActions>
                </Dialog>
            )}
        </div>
    )
}
