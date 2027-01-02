import { Typography } from '@mui/material'
import type { AppointmentView } from '@/api/appointments'
import { formatBranchInstant } from '@/utils/branchDate'
import { useLanguage } from '@/hooks/useLanguage'
import { appointmentMessages } from '@/locales/appointments'

type Props = { history: AppointmentView['history']; timeZone: string }

export function AppointmentHistory({ history, timeZone }: Props) {
    const { language } = useLanguage()
    const copy = appointmentMessages[language]
    return (
        <div className="appointment-editor__section">
            {history.length === 0 ? (
                <Typography variant="body2" color="text.secondary">
                    {copy.editor.noHistory}
                </Typography>
            ) : (
                <ul className="appointment-editor__history">
                    {history.map(entry => (
                        <li key={entry.id} className="appointment-editor__history-item">
                            <div className="appointment-editor__history-head">
                                <strong>{copy.historyEvents[entry.eventType] ?? entry.eventType}</strong>
                                <Typography variant="caption" color="text.secondary">
                                    {formatBranchInstant(entry.occurredAt, timeZone, language)}
                                </Typography>
                            </div>
                            <Typography variant="body2" color="text.secondary">
                                {entry.previousStartAt && entry.newStartAt && entry.previousStartAt !== entry.newStartAt
                                    ? `${formatBranchInstant(entry.previousStartAt, timeZone, language)} → ${formatBranchInstant(entry.newStartAt, timeZone, language)}`
                                    : entry.previousStatus && entry.previousStatus !== entry.newStatus
                                      ? `${copy.statuses[entry.previousStatus]} → ${copy.statuses[entry.newStatus]}`
                                      : copy.statuses[entry.newStatus]}
                            </Typography>
                            {entry.reason && (
                                <Typography variant="body2" className="appointment-editor__history-reason">
                                    {entry.reason}
                                </Typography>
                            )}
                        </li>
                    ))}
                </ul>
            )}
        </div>
    )
}
