/// <reference types="vite/client" />

interface ImportMetaEnv {
  /** API origin when it is not served from the same origin (default: same origin, `/api` proxied). */
  readonly VITE_API_URL?: string
}

interface ImportMeta {
  readonly env: ImportMetaEnv
}
