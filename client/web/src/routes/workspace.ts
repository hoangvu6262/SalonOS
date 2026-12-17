import { can, grants } from '../features/access/capabilities'
import type { Access } from '../features/access/accessApi'

export const routes = { overview: '#overview', roles: '#roles',
  assignments: '#assignments', features: '#features' } as const
export function permitted(hash: string, org?: Access) {
  if (!org || org.branchId !== null) return routes.overview
  if ((hash === routes.roles || hash === routes.assignments) && can(org, grants.roles)) return hash
  if (hash === routes.features && can(org, grants.features)) return hash
  return routes.overview
}
