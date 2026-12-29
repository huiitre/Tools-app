import type { Mission } from '../types/missions.types'
import type { MissionObjective, MissionProgress } from './missionObjective.types'

// Cibles d'une faction à abattre.

// Un donneur ne compte une cible que pour sa plus ancienne mission inachevée ; deux donneurs la comptent chacun.
export function recordKill(missions: Mission[], victimFaction: string): Mission[] {
  const servedFactions = new Set<string | null>()
  return missions.map(mission => {
    const targets = mission.targets
    if (!targets || targets.destroyed === null || targets.faction !== victimFaction) return mission
    if (mission.readyToTurnIn || targets.destroyed >= targets.needed || servedFactions.has(mission.faction)) return mission
    servedFactions.add(mission.faction)
    return { ...mission, targets: { ...targets, destroyed: targets.destroyed + 1 } }
  })
}

export const killObjective: MissionObjective = {
  progressOf(missions) {
    const progress = new Map<number, MissionProgress>()
    for (const { id, targets } of missions) {
      if (!targets) continue
      const label = targets.destroyed === null
        ? `${targets.needed} cible${targets.needed > 1 ? 's' : ''}`
        : `${targets.destroyed} / ${targets.needed}`
      progress.set(id, { label, done: false })
    }
    return progress
  },
}
