import type { Access } from '@/api/access'

export type AdminProps = {
    organizationId: string
    organizationName: string
    organizationAccess: Access
    refresh: () => void
    recheck: () => void
}
