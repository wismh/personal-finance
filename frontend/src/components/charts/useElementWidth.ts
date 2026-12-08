import { useEffect, useRef, useState, type RefObject } from 'react'

/** Width of the referenced element, updated on resize (falls back to `initial` where ResizeObserver is missing). */
export function useElementWidth<T extends HTMLElement = HTMLDivElement>(initial = 600): [RefObject<T | null>, number] {
  const ref = useRef<T>(null)
  const [width, setWidth] = useState(initial)
  useEffect(() => {
    const el = ref.current
    if (!el || typeof ResizeObserver === 'undefined') return undefined
    const observer = new ResizeObserver(([entry]) => {
      if (entry) setWidth(Math.max(240, Math.round(entry.contentRect.width)))
    })
    observer.observe(el)
    return () => observer.disconnect()
  }, [])
  return [ref, width]
}
