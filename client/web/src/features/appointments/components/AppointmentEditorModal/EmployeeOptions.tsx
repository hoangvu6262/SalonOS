import { Alert, Button, CircularProgress, FormControlLabel, Radio, RadioGroup, Stack, Typography } from '@mui/material'
import type { CheckAppointmentResult } from '@/api/appointments'
import { useLanguage } from '@/hooks/useLanguage'
import { appointmentMessages } from '@/locales/appointments'

export function EmployeeOptions({
    loading,
    result,
    error,
    selectedEmployeeId,
    onSelectEmployee,
    allowUnassigned,
    retry,
    busy,
}: {
    loading: boolean
    result: CheckAppointmentResult | null
    error: string | null
    selectedEmployeeId: string
    onSelectEmployee: (id: string) => void
    allowUnassigned: boolean
    retry: () => void
    busy: boolean
}) {
    const { language } = useLanguage()
    const copy = appointmentMessages[language]

    if (loading) {
        return (
            <div className="appointment-editor__availability">
                <Stack direction="row" spacing={1} alignItems="center" className="appointment-editor__check-status">
                    <CircularProgress size={16} />
                    <Typography variant="body2" color="text.secondary">
                        {copy.editor.checkingAvailability}
                    </Typography>
                </Stack>
            </div>
        )
    }

    if (error) {
        return (
            <Alert
                severity="warning"
                variant="outlined"
                action={<Button onClick={retry}>{copy.actions.refresh}</Button>}
            >
                {error}
            </Alert>
        )
    }

    if (!result) return null

    const durationMins = Math.round(
        (Date.parse(result.window.serviceEndUtc) - Date.parse(result.window.startUtc)) / 60000
    )
    const cleanupMins = Math.round(
        (Date.parse(result.window.cleanupEndUtc) - Date.parse(result.window.serviceEndUtc)) / 60000
    )

    return (
        <div className="appointment-editor__availability">
            <Typography variant="caption" color="text.secondary">
                {copy.editor.durationSummary(durationMins, cleanupMins)}
            </Typography>
            {!allowUnassigned && result.eligibleEmployees.length === 1 && !selectedEmployeeId && (
                <Alert severity="info" variant="outlined" className="appointment-editor__single-hint">
                    {copy.editor.singleEligibleHint}
                </Alert>
            )}

            {result.eligibleEmployees.length > 0 && (
                <Typography variant="subtitle2" className="appointment-editor__group-title">
                    {copy.editor.eligibleHeading}
                </Typography>
            )}

            <RadioGroup
                aria-label={copy.editor.eligibleHeading}
                value={selectedEmployeeId}
                onChange={event => onSelectEmployee(event.target.value)}
            >
                {allowUnassigned && result.hasUnassignedPlace && (
                    <FormControlLabel
                        value=""
                        control={<Radio size="small" />}
                        disabled={busy}
                        label={copy.editor.leaveUnassigned}
                    />
                )}
                {result.eligibleEmployees.length === 0 ? (
                    <Typography variant="body2" color="text.secondary" className="appointment-editor__empty-note">
                        {copy.editor.noEligibleEmployees}
                    </Typography>
                ) : (
                    result.eligibleEmployees.map(emp => (
                        <FormControlLabel
                            key={emp.id}
                            value={emp.id}
                            disabled={busy}
                            control={<Radio size="small" />}
                            label={`${emp.fullName} (${emp.code})`}
                        />
                    ))
                )}
            </RadioGroup>
        </div>
    )
}
