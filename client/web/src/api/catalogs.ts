import { apiClient } from '@/api/client'
import { orgPath } from '@/api/access'
import type { ApiResponse } from '@/api/response'

const paths = { paymentMethods: '/payment-methods', customerSources: '/customer-sources' } as const
export type CatalogKind = keyof typeof paths
type PaymentInput = { name: string; note: string; percentage: string }
type SourceInput = PaymentInput & { fixedFee: string; currency: string | null }
type Entry = { id: string; version: number; isActive: boolean }
export type PaymentMethod = Entry & PaymentInput
export type CustomerSource = Entry & SourceInput
export type CatalogRow = PaymentMethod | CustomerSource
export type CatalogInput =
    { kind: 'paymentMethods'; values: PaymentInput } | { kind: 'customerSources'; values: SourceInput }
type Scope = { includeInactive: true; branchId?: never } | { branchId?: string; includeInactive?: never }

const root = (organization: string, kind: CatalogKind) => orgPath(organization) + paths[kind]
const itemPath = (organization: string, kind: CatalogKind, id: string) =>
    root(organization, kind) + '/' + encodeURIComponent(id)

export async function listCatalog(
    organization: string,
    kind: CatalogKind,
    scope: Scope,
    search: string,
    signal: AbortSignal
) {
    const response = await apiClient.get<ApiResponse<CatalogRow[]>>(root(organization, kind), {
        params: { ...scope, search: search || undefined },
        signal,
    })
    return response.data.data
}

export async function readCatalogEntry(
    organization: string,
    kind: CatalogKind,
    id: string,
    branchId: string | undefined,
    signal: AbortSignal
) {
    const response = await apiClient.get<ApiResponse<CatalogRow>>(itemPath(organization, kind, id), {
        params: { branchId },
        signal,
    })
    return response.data.data
}

export function saveCatalogEntry(organization: string, { kind, values }: CatalogInput, item?: CatalogRow) {
    return item
        ? apiClient.put<ApiResponse<CatalogRow>>(itemPath(organization, kind, item.id), {
              ...values,
              expectedVersion: item.version,
          })
        : apiClient.post<ApiResponse<CatalogRow>>(root(organization, kind), values)
}

export function toggleCatalogEntry(organization: string, kind: CatalogKind, item: CatalogRow) {
    const action = item.isActive ? '/deactivate' : '/reactivate'
    return apiClient.post<ApiResponse<CatalogRow>>(itemPath(organization, kind, item.id) + action, {
        expectedVersion: item.version,
    })
}
