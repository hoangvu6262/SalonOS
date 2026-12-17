import { z } from 'zod'
import { system } from '@/constants/system'
import { apiClient } from '@/api/client'

const readinessSchema = z.object({ status: z.literal(system.healthyStatus) })

export async function checkReadiness(signal: AbortSignal): Promise<void> {
    const response = await apiClient.get<unknown>(system.readinessPath, { signal })
    readinessSchema.parse(response.data)
}
