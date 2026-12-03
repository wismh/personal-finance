import { useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react'

/**
 * Runs `load` whenever `deps` change. Keeps the previous data while reloading so the page does not flash;
 * `loading` is true until the result for the current deps arrives.
 */
export function useAsync(load, deps) {
  const loadRef = useRef(load)
  useLayoutEffect(() => {
    loadRef.current = load
  })

  const [reloadToken, setReloadToken] = useState(0)
  const key = `${JSON.stringify(deps)}#${reloadToken}`
  const [state, setState] = useState({ key: null, data: undefined, error: null })

  useEffect(() => {
    let cancelled = false
    loadRef.current().then(
      (data) => !cancelled && setState({ key, data, error: null }),
      (error) => !cancelled && setState((s) => ({ key, data: s.data, error })),
    )
    return () => {
      cancelled = true
    }
  }, [key])

  const reload = useCallback(() => setReloadToken((t) => t + 1), [])
  return { data: state.data, error: state.key === key ? state.error : null, loading: state.key !== key, reload }
}
