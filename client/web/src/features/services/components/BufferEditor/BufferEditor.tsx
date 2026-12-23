import { Controller, useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import type { z } from 'zod'
import { InputField } from '@/components/InputField/InputField'
import { useLanguage } from '@/hooks/useLanguage'
import { servicesMessages } from '@/locales/services'
import { bufferEdit, organizationBufferEdit } from '@/features/services/schemas/service'
import { saveBuffer, type ServiceList } from '@/api/services'
import type { EditorProps } from '@/features/services/components/ServiceEditor/ServiceEditor'

export function BufferEditor({
    org,
    formId,
    submit,
    branch,
    data,
}: EditorProps & { branch: string | null; data: ServiceList }) {
    const t = servicesMessages[useLanguage().language]
    const { control, handleSubmit } = useForm<z.infer<typeof bufferEdit>>({
        resolver: zodResolver(branch ? bufferEdit : organizationBufferEdit),
        defaultValues: {
            bufferMinutes: branch ? data.branchBuffer : data.organizationBuffer,
            expectedVersion: data.bufferVersion,
        },
    })
    return (
        <form id={formId} onSubmit={handleSubmit(value => submit(() => saveBuffer(org, branch, value)))}>
            <Controller
                name="bufferMinutes"
                control={control}
                render={({ field, fieldState }) => (
                    <InputField
                        label={t.buffer}
                        type="number"
                        value={field.value ?? ''}
                        inputRef={field.ref}
                        onChange={event =>
                            field.onChange(event.target.value === '' ? null : Number(event.target.value))
                        }
                        error={fieldState.invalid}
                        helperText={
                            fieldState.invalid
                                ? t.invalid
                                : branch && t.inherit + ' · ' + data.organizationBuffer + ' ' + t.minutes
                        }
                    />
                )}
            />
        </form>
    )
}
