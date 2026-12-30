import type { AppointmentStatus } from '@/api/appointments'

export function statusColor(status: AppointmentStatus): 'default' | 'warning' | 'info' | 'success' {
    switch (status) {
        case 'pending_assignment':
            return 'warning'
        case 'pending_confirmation':
            return 'info'
        case 'confirmed':
            return 'success'
        case 'cancelled':
            return 'default'
    }
}
