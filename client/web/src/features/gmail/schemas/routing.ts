import { z } from 'zod'
const label = z.string().trim().nullable()
const branch = z
    .object({ branchId: z.uuid(), storeId: label, salonName: label, address: label })
    .refine(v => !!(v.storeId || v.salonName || v.address), { path: ['storeId'], message: 'routing.identifier' })
const staff = z.object({ employeeId: z.uuid(), alias: z.string().trim().min(1) })
const unique = (keys: string[]) => new Set(keys).size === keys.length
const serviceMappings = z
    .array(
        z.object({
            branchId: z.uuid(),
            label: z.string().trim().min(1),
            serviceIds: z.array(z.uuid()).min(1).refine(unique, { message: 'routing.duplicateService' }),
        })
    )
    .refine(values => unique(values.map(m => JSON.stringify([m.branchId, m.label.normalize('NFKC').trim()]))), {
        message: 'routing.duplicateMapping',
    })
const source = z
    .object({
        provider: z.string().min(1),
        customerSourceId: z.uuid(),
        enabled: z.boolean(),
        branches: z.array(branch),
        staff: z.array(staff),
        services: serviceMappings.nullish(),
    })
    .refine(v => unique(v.branches.flatMap(b => (b.storeId ? [b.storeId] : []))), {
        path: ['branches'],
        message: 'routing.duplicateStore',
    })
    .refine(v => unique(v.staff.map(a => JSON.stringify([a.employeeId, a.alias.normalize('NFKC').trim()]))), {
        path: ['staff'],
        message: 'routing.duplicateAlias',
    })
export const routing = z.object({ version: z.number().int().positive(), sources: z.array(source) })
export type RoutingEdit = z.infer<typeof routing>
