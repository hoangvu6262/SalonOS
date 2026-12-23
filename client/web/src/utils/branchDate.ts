export function branchDate(timeZone: string) {
    return new Intl.DateTimeFormat('sv-SE', { year: 'numeric', month: '2-digit', day: '2-digit', timeZone }).format(
        new Date()
    )
}
