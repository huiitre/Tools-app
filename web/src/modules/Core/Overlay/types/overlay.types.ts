// Ce qu'affiche un overlay : un composant du registre (le slot) et un cadre dont chaque élément est facultatif.
export interface OverlayState {
  component: string
  props?: Record<string, unknown>
  title?: string
  closable?: boolean
  lockable?: boolean
  borderColor?: string
}

export interface OverlayOpenOptions {
  id: string
  component: string
  props?: Record<string, unknown>
  title?: string
  closable?: boolean
  lockable?: boolean
  borderColor?: string
}

export interface OverlayEvent {
  id: string
  name: string
  payload?: unknown
}

export interface OverlayClosed {
  id: string
  // true : croix de l'overlay ; false : fermé par Tools, ou avec lui.
  byUser: boolean
}

export interface OverlaySubscriber {
  onEvent: (name: string, payload: unknown) => void
  onClosed: (byUser: boolean) => void
}
