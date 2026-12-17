export const system = {
    applicationName: 'SalonOS',
    rootElementId: 'root',
    rootElementRequired: 'Root element is missing.',
    apiTimeoutMs: 10_000,
    emptyApiBaseUrl: '',
    readinessPath: '/health/ready',
    statusPath: '/status',
    healthyStatus: 'healthy',
} as const

export const serviceStates = { pending: 'pending', ready: 'ready', unavailable: 'unavailable' } as const
