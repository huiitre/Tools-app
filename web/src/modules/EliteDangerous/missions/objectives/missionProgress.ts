import type { StockLine } from '@/modules/EliteDangerous/shared/types/stock.types'
import type { Mission } from '../types/missions.types'
import { cargoObjective } from './cargoObjective'
import { killObjective } from './killObjective'
import type { MissionObjective, MissionProgress } from './missionObjective.types'

// Un nouveau genre d'objectif s'ajoute ici. Une mission sans objectif suivi (données, don…) n'a pas d'avancement.
const OBJECTIVES: MissionObjective[] = [killObjective, cargoObjective]

// Avancement par identifiant de mission. missions : toutes celles en cours, la soute se partage entre elles.
export function missionProgress(missions: Mission[], hold: StockLine[] | null): Record<number, MissionProgress> {
  const progress: Record<number, MissionProgress> = {}
  for (const objective of OBJECTIVES) {
    for (const [id, value] of objective.progressOf(missions, hold)) progress[id] = value
  }
  for (const mission of missions) {
    if (mission.readyToTurnIn) progress[mission.id] = { label: 'À rendre', done: true }
  }
  return progress
}
