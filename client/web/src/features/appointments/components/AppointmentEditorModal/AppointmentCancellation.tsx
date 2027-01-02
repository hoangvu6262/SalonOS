import type { FormEventHandler } from 'react'
import { Typography } from '@mui/material'
import { Controller, type UseFormReturn } from 'react-hook-form'
import { InputField } from '@/components/InputField/InputField'
import type { CancelAppointmentFormValues } from '@/features/appointments/schemas/appointment'
import { validationText } from '@/features/appointments/utils/errorMessage'
import { useLanguage } from '@/hooks/useLanguage'
import { appointmentMessages } from '@/locales/appointments'

type Props = { form: UseFormReturn<CancelAppointmentFormValues>; onSubmit: FormEventHandler<HTMLFormElement> }
export function AppointmentCancellation({ form, onSubmit }: Props) {
    const { language } = useLanguage()
    const copy = appointmentMessages[language]
    return (
        <form className="appointment-editor__section" onSubmit={onSubmit} noValidate>
            <Typography variant="body2" color="text.secondary">
                {copy.editor.cancelHint}
            </Typography>
            <Controller
                control={form.control}
                name="reason"
                render={({ field }) => (
                    <InputField
                        {...field}
                        label={copy.editor.cancelReason}
                        multiline
                        minRows={2}
                        error={!!form.formState.errors.reason}
                        helperText={validationText(form.formState.errors.reason?.message, language)}
                    />
                )}
            />
        </form>
    )
}
