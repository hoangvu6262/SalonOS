import { apiClient } from '@/api/client'
import type { ApiResponse } from '@/api/response'
import { orgPath, readOrg } from '@/api/access'

export type RoleInput = { name: string; permissions: string[] }
export type Role = RoleInput & { id: string; version: number; isActive: boolean; templateCode: string | null }
export type Permission = { code: string; featureCode: string; displayKey: string }
const rolePath = (id: string) => orgPath(id) + '/roles'
export const roles = (id: string, signal: AbortSignal) => readOrg<Role[]>(id, '/roles', signal)
export const catalog = (id: string, signal: AbortSignal) => readOrg<Permission[]>(id, '/permission-catalog', signal)
export const saveRole = (id: string, input: RoleInput, role?: Role) =>
    role
        ? apiClient.put<ApiResponse<Role>>(rolePath(id) + '/' + role.id, { ...input, expectedVersion: role.version })
        : apiClient.post<ApiResponse<Role>>(rolePath(id), input)
export const disableRole = (id: string, role: Role) =>
    apiClient.post<ApiResponse<Role>>(rolePath(id) + '/' + role.id + '/disable', { expectedVersion: role.version })

export type Target = { memberId: string; email: string; branches: { id: string; name: string }[] }
export type Assignment = { id: string; memberId: string; branchId: string | null; roleId: string; version: number }
const assignmentsPath = '/role-assignments'
export const assignmentData = (id: string, signal: AbortSignal) =>
    Promise.all([
        roles(id, signal),
        readOrg<Target[]>(id, '/role-assignment-options', signal),
        readOrg<Assignment[]>(id, assignmentsPath, signal),
    ])
export function assign(id: string, memberId: string, branchId: string | null, roleId: string, current?: Assignment) {
    return apiClient.put<ApiResponse<Assignment>>(orgPath(id) + '/members/' + memberId + '/role-assignment', {
        roleId,
        branchId,
        expectedVersion: current?.version ?? null,
    })
}
export function removeAssignment(id: string, current: Assignment) {
    return apiClient.delete<ApiResponse<Assignment>>(orgPath(id) + assignmentsPath + '/' + current.id, {
        params: { expectedVersion: current.version },
    })
}

export type Feature = { code: string; displayKey: string; version: number; isEnabled: boolean; isToggleable: boolean }
const featuresPath = '/features'
export const features = (id: string, signal: AbortSignal) => readOrg<Feature[]>(id, featuresPath, signal)
export const setFeature = (id: string, item: Feature, isEnabled: boolean) =>
    apiClient.put<ApiResponse<Feature>>(orgPath(id) + featuresPath + '/' + encodeURIComponent(item.code), {
        isEnabled,
        expectedVersion: item.version,
    })
