// Validate the integer part as text to retain all 19 significant digits.
export const amountPattern = /^(?:0|[1-9]\d{0,14})(?:\.\d{1,4})?$/
