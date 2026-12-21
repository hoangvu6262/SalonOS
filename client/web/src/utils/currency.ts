const symbols = new Map<string, string>()

export const currencyCodes = Intl.supportedValuesOf('currency')

export function currencySymbol(currency: string) {
    const cached = symbols.get(currency)
    if (cached !== undefined) return cached
    const symbol = new Intl.NumberFormat('en', { style: 'currency', currency, currencyDisplay: 'narrowSymbol' })
        .formatToParts(0)
        .find(part => part.type === 'currency')?.value
    const unit = symbol && symbol !== currency ? symbol : ''
    symbols.set(currency, unit)
    return unit
}

export function currencyLabel(code?: string) {
    const currency = code?.trim().toUpperCase()
    if (!currency || !/^[A-Z]{3}$/.test(currency)) return ''
    return [currency, currencySymbol(currency)].filter(Boolean).join(' ')
}
