// Ce que l'overlay Road to Riches affiche : le système en cours et ses planètes.
export interface R2rOverlayBody {
  id64: number
  label: string
  subtype: string
  distance: number
  done: boolean
}

export interface R2rOverlaySystem {
  name: string
  jumps: number
  bodies: R2rOverlayBody[]
}

export interface R2rOverlayProps {
  systemIndex: number
  systemCount: number
  // Absent quand la route est terminée.
  system: R2rOverlaySystem | null
}

export interface R2rOverlayToggleBody {
  systemIndex: number
  bodyId: number
  checked: boolean
}

export interface R2rOverlayCompleteSystem {
  systemIndex: number
}
