import { useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react'

export interface AsyncResult<T> {
  data: T | undefined
  error: Error | null
  loading: boolean
  reload: () => void
}

interface AsyncState<T> {
  key: string | null
  data: T | undefined
  error: Error | null
}

/**
 * Runs `load` whenever `deps` change. Keeps the previous data while reloading so the page does not flash;
 * `loading` is true until the result for the current deps arrives.
 */
export function useAsync<T>(load: () => Promise<T>, deps: readonly unknown[]): AsyncResult<T> {
  const loadRef = useRef(load)
  useLayoutEffect(() => {
    loadRef.current = load
  })

  const [reloadToken, setReloadToken] = useState(0)
  const key = `${JSON.stringify(deps)}#${reloadToken}`
  const [state, setState] = useState<AsyncState<T>>({ key: null, data: undefined, error: null })

  useEffect(() => {
    let cancelled = false
    loadRef.current().then(
      (data) => !cancelled && setState({ key, data, error: null }),
      (error: unknown) =>
        !cancelled &&
        setState((s) => ({ key, data: s.data, error: error instanceof Error ? error : new Error(String(error)) })),
    )
    return () => {
      cancelled = true
    }
  }, [key])

  const reload = useCallback(() => setReloadToken((t) => t + 1), [])
  return { data: state.data, error: state.key === key ? state.error : null, loading: state.key !== key, reload }
}
