// Ce qu'affiche un overlay : un composant du registre (le slot) et un cadre dont chaque élément est facultatif.
export interface OverlayState {
  component: string
  props?: Record<string, unknown>
  title?: string
  closable?: boolean
  lockable?: boolean
  // Identifiant de l'overlay auquel celui-ci peut se coller ; l'utilisateur choisit le côté en le déplaçant.
  dockTo?: string
  // Libre à la première ouverture, à côté de dockTo ; sans ce choix, collé en haut.
  startsFree?: boolean
  // Coin bas-droit pour redimensionner, déverrouillé seulement.
  resizable?: boolean
  borderColor?: string
  // Texte du bandeau de titre, posé sur borderColor.
  titleColor?: string
}

export interface OverlayOpenOptions {
  id: string
  component: string
  props?: Record<string, unknown>
  title?: string
  closable?: boolean
  lockable?: boolean
  dockTo?: string
  startsFree?: boolean
  resizable?: boolean
  borderColor?: string
  titleColor?: string
}

// Dimensions imposées à un overlay collé à un autre ; largeur null : celle de son contenu.
export interface OverlayLayout {
  width: number | null
  maxHeight: number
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
