import { useCallback, useState } from 'react'
import type { z } from 'zod'
import { Controller, useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import {
    Accordion,
    AccordionSummary,
    AccordionDetails,
    Alert,
    Box,
    Button,
    Chip,
    Stack,
    Typography,
} from '@mui/material'
import ExpandMoreRounded from '@mui/icons-material/ExpandMoreRounded'
import ChevronLeftRounded from '@mui/icons-material/ChevronLeftRounded'
import ChevronRightRounded from '@mui/icons-material/ChevronRightRounded'
import { readBookings, type Mailbox, type ParsedBooking } from '@/api/gmail'
import { InputField } from '@/components/InputField/InputField'
import { SelectField } from '@/components/SelectField/SelectField'
import { Modal } from '@/components/Modal/Modal'
import { AdminLoading, AdminReadFailure } from '@/features/administration/components/AdminState/AdminState'
import type { AdminProps } from '@/features/administration/types/AdminProps'
import { bookingFilters } from '@/features/gmail/schemas/connection'
import { useLanguage } from '@/hooks/useLanguage'
import { useScopedRead } from '@/hooks/useScopedRead'
import { gmailMessages } from '@/locales/gmail'

function BookingDetails({ item }: { item: ParsedBooking }) {
    const { language } = useLanguage()
    const t = gmailMessages[language]
    const review = item.status === 'NeedsReview'
    const reason =
        item.reason && Object.hasOwn(t.reasons, item.reason)
            ? t.reasons[item.reason as keyof typeof t.reasons]
            : t.reviewFallback
    // LocalStart is a salon wall time. Do not shift it to the viewer's time zone.
    const visit = item.localStart?.slice(0, 16).replace('T', ' ')
    const yen = new Intl.NumberFormat(language, { style: 'currency', currency: 'JPY' })
    const fields = [
        [t.provider, item.provider],
        [t.source, item.customerSource],
        [t.salon, item.salonName],
        [t.branch, item.branch],
        [t.store, item.storeId],
        [t.address, item.address],
        [t.alias, item.noPreference ? t.noPreference : item.requestedEmployee],
        [t.employee, item.employee],
        [t.visit, visit],
        [t.duration, item.durationMinutes?.toLocaleString(language, { style: 'unit', unit: 'minute' })],
        [t.service, item.service],
        [t.processed, new Date(item.processedAt).toLocaleString(language)],
        [t.quoted, item.quoted != null ? yen.format(item.quoted) : null],
        [t.points, item.points?.toLocaleString(language)],
        [t.expected, item.expected != null ? yen.format(item.expected) : null],
    ] as const
    return (
        <Accordion variant="outlined" disableGutters slotProps={{ transition: { unmountOnExit: true } }}>
            <AccordionSummary expandIcon={<ExpandMoreRounded />}>
                <Stack
                    component="span"
                    direction={{ xs: 'column', sm: 'row' }}
                    alignItems={{ xs: 'start', sm: 'center' }}
                    spacing={1}
                    width="100%"
                >
                    <Box component="span" flex={1}>
                        <Typography component="span" display="block" fontWeight={600}>
                            {item.reference || t.noReference}
                        </Typography>
                        <Typography component="span" variant="body2" color="text.secondary">
                            {[visit, item.branch, item.service].filter(Boolean).join(' · ')}
                        </Typography>
                    </Box>
                    <Chip
                        component="span"
                        size="small"
                        color={review ? 'warning' : 'success'}
                        label={review ? t.review : t.parsed}
                    />
                </Stack>
            </AccordionSummary>
            <AccordionDetails>
                {review && <Alert severity="warning">{reason}</Alert>}
                <Box
                    component="dl"
                    display="grid"
                    gridTemplateColumns={{ xs: 'minmax(0,1fr)', sm: 'repeat(2,minmax(0,1fr))' }}
                    gap={2}
                    mb={0}
                >
                    {fields.map(([label, value]) => (
                        <div key={label}>
                            <Typography component="dt" color="text.secondary" variant="caption">
                                {label}
                            </Typography>
                            <Typography component="dd" variant="body2">
                                {value ?? '—'}
                            </Typography>
                        </div>
                    ))}
                </Box>
            </AccordionDetails>
        </Accordion>
    )
}

export function BookingEmails({
    row,
    revision,
    close,
    ...props
}: AdminProps & { row: Mailbox; revision: number; close: () => void }) {
    const { language } = useLanguage()
    const t = gmailMessages[language]
    const [page, setPage] = useState(1)
    const { control, register } = useForm<z.infer<typeof bookingFilters>>({
        resolver: zodResolver(bookingFilters),
        defaultValues: { search: '', status: '' },
    })
    const { ref, ...search } = register('search', { onChange: () => setPage(1) })
    const [term, status] = useWatch({ control, name: ['search', 'status'] })
    const query = term.trim()
    const org = props.organizationId
    const load = useCallback(
        (signal: AbortSignal) => readBookings(org, row, query, status, page, signal),
        [org, row, query, status, page]
    )
    const { state, retry } = useScopedRead(
        JSON.stringify([org, row.id, row.branchId, query, status, page]),
        load,
        undefined,
        revision
    )
    return (
        <Modal
            open
            size="wide"
            title={t.bookings}
            closeLabel={t.close}
            onClose={close}
            actions={
                <>
                    <Button aria-label={t.previous} disabled={page === 1} onClick={() => setPage(page - 1)}>
                        <ChevronLeftRounded />
                    </Button>
                    <Typography variant="body2">{page}</Typography>
                    <Button
                        aria-label={t.next}
                        disabled={state.status !== 'ready' || !state.data.hasMore}
                        onClick={() => setPage(page + 1)}
                    >
                        <ChevronRightRounded />
                    </Button>
                    <Button onClick={close}>{t.close}</Button>
                </>
            }
        >
            <Stack spacing={2} sx={{ overflowWrap: 'anywhere' }}>
                <Typography variant="body2" color="text.secondary">
                    {row.email}
                </Typography>
                <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
                    <InputField {...search} inputRef={ref} label={t.bookingSearch} type="search" />
                    <Controller
                        control={control}
                        name="status"
                        render={({ field }) => (
                            <SelectField
                                label={t.status}
                                value={field.value}
                                inputRef={field.ref}
                                onChange={value => {
                                    setPage(1)
                                    field.onChange(value)
                                }}
                                placeholder={t.all}
                                allowEmpty
                                options={[
                                    { id: 'Parsed', name: t.parsed },
                                    { id: 'NeedsReview', name: t.review },
                                ]}
                            />
                        )}
                    />
                </Stack>
                {state.status === 'failed' ? (
                    <AdminReadFailure {...props} error={state.error} retry={retry} />
                ) : state.status === 'loading' ? (
                    <AdminLoading />
                ) : !state.data.items.length ? (
                    <Typography>{t.noBookings}</Typography>
                ) : (
                    <div>
                        {state.data.items.map(item => (
                            <BookingDetails key={item.id} item={item} />
                        ))}
                    </div>
                )}
            </Stack>
        </Modal>
    )
}
