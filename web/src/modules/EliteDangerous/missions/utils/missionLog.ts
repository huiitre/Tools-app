import type { Mission, MissionCheck, MissionDestination } from '../types/missions.types'

// Règles de suivi des missions en cours, dans l'ordre où elles ont été acceptées.

export function acceptMission(missions: Mission[], accepted: Mission): Mission[] {
  return [...missions.filter(mission => mission.id !== accepted.id), accepted]
}

export function endMission(missions: Mission[], id: number): Mission[] {
  return missions.filter(mission => mission.id !== id)
}

// Le jeu ne change la destination qu'une fois l'objectif rempli : elle devient le lieu où se faire payer.
export function redirectMission(missions: Mission[], id: number, destination: MissionDestination | null): Mission[] {
  return missions.map(mission => mission.id === id
    ? { ...mission, destination: destination ?? mission.destination, readyToTurnIn: true }
    : mission)
}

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

// La liste du jeu fait foi : certaines missions finissent sans aucun événement. Ce que Tools savait déjà est gardé.
export function checkMissions(missions: Mission[], check: MissionCheck): Mission[] {
  const listed = new Map(check.active.map(mission => [mission.id, mission]))
  const kept = missions.filter(mission => listed.has(mission.id))
  const unknown = check.active.filter(mission => !missions.some(known => known.id === mission.id))
  return [...kept, ...unknown].map(mission => ({
    ...mission,
    expiresAt: mission.expiresAt ?? listed.get(mission.id)!.expiresAt,
    readyToTurnIn: mission.readyToTurnIn || check.readyIds.includes(mission.id),
  }))
}
