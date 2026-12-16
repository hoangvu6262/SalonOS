export type ApiResponse<T> = {
  success: true
  data: T
  meta?: { nextCursor?: string | null }
}

export type ApiErrorResponse = {
  success: false
  error: {
    code: string
    message: string
    fieldErrors?: Record<string, string[]>
    traceId: string
  }
}
