import { apiClient } from '@/api/client'
import { orgPath, readOrg } from '@/api/access'
import type { ApiResponse } from '@/api/response'
export type Period = { start: number; end: number }
export type DateEdit = { day: string; dayOff: boolean; remove: boolean; periods: Period[] }
type ScheduleEdit = {
    expectedVersion: number
    week: { weekday: number; periods: Period[] }[]
    exception: DateEdit | null
}
export type ScheduleRow = { employeeId: string; name: string; week: ScheduleEdit['week']; exceptions: DateEdit[] }
type ScheduleView = { version: number; rows: ScheduleRow[] }
const schedulePath = (branch: string) => '/branches/' + encodeURIComponent(branch) + '/availability/schedule'
export const readSchedule = (org: string, branch: string, weekOf: string, signal: AbortSignal) =>
    readOrg<ScheduleView>(org, schedulePath(branch) + '?weekOf=' + encodeURIComponent(weekOf), signal)
export const saveSchedule = (org: string, branch: string, employee: string, body: ScheduleEdit) =>
    apiClient.put<ApiResponse<number>>(orgPath(org) + schedulePath(branch) + '/' + encodeURIComponent(employee), body)
