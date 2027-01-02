import { useState, useEffect, useReducer } from 'react'

type ReadState<T> =
    | { key: string; status: 'ready'; data: T }
    | { key: string; status: 'failed'; error: unknown }
    | { key: string; status: 'loading' }
export function useScopedRead<T>(
    key: string,
    load: ((signal: AbortSignal) => Promise<T>) | null,
    refresh?: unknown,
    revision?: number
) {
    const [result, setResult] = useState<ReadState<T>>({ key, status: 'loading' })
    const [attempt, retry] = useReducer((value: number) => value + 1, 0)
    const [completedAttempt, setCompletedAttempt] = useState(0)
    useEffect(() => {
        // An inactive view keeps its last matching result without issuing a background request.
        if (!load) return
        const request = new AbortController()
        const { signal } = request
        void load(signal).then(
            data => {
                if (signal.aborted) return
                setResult({ key, status: 'ready', data })
                setCompletedAttempt(attempt)
            },
            error => {
                if (signal.aborted) return
                setResult({ key, status: 'failed', error })
                setCompletedAttempt(attempt)
            }
        )
        return () => request.abort()
    }, [key, load, attempt, refresh, revision])
    const state: ReadState<T> = result.key === key ? result : { key, status: 'loading' }
    return { state, retry, reloading: attempt !== completedAttempt }
}
