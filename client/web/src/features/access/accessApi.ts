import { apiClient } from '../../api/client'
import type { ApiResponse } from '../../api/response'
import type { Session } from '../authentication/sessionApi'

export type Access = { organizationId: string, memberId: string, branchId: string | null,
  enabledFeatures: string[], permissions: string[] }
export type Branch = { id: string, name: string, timeZone: string }
export const orgPath = (id: string) => '/api/v1/organizations/' + encodeURIComponent(id)
export async function readOrg<T>(id: string, path: string, signal: AbortSignal) {
  return (await apiClient.get<ApiResponse<T>>(orgPath(id) + path, { signal })).data.data
}
export const branches = (id: string, signal: AbortSignal) => readOrg<Branch[]>(id, '/my-branches', signal)
export const access = (id: string, branch: string | null, signal: AbortSignal) =>
  readOrg<Access>(id, branch ? '/access?branchId=' + encodeURIComponent(branch) : '/access', signal)

export type ShellProps = { session: Session, logout: () => Promise<void>,
  restore: (wasSignedIn?: boolean) => Promise<void> }
export type AdminProps = { organizationId: string, organizationName: string, organizationAccess: Access,
  refresh: () => void, recheck: () => void }
