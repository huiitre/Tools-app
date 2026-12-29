import type { StockLine } from '@/modules/EliteDangerous/shared/types/stock.types'
import type { Mission } from '../types/missions.types'

// done : il ne reste qu'à aller livrer ou se faire payer.
export interface MissionProgress {
  label: string
  done: boolean
}

// Un genre d'objectif : dit où en sont les missions qui l'ont, les autres sont absentes de la réponse.
export interface MissionObjective {
  // hold : soute du vaisseau piloté, null si elle est inconnue.
  progressOf(missions: Mission[], hold: StockLine[] | null): Map<number, MissionProgress>
}
