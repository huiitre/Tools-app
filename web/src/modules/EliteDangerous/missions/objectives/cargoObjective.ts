import type { Mission } from '../types/missions.types'
import { sortMissions } from '../utils/missionView'
import type { MissionObjective, MissionProgress } from './missionObjective.types'

// Marchandise à réunir en soute, puis à livrer.

export function recordDeposit(missions: Mission[], id: number, delivered: number): Mission[] {
  return missions.map(mission => mission.id === id && mission.cargo
    ? { ...mission, cargo: { ...mission.cargo, delivered }, readyToTurnIn: mission.readyToTurnIn || delivered >= mission.cargo.needed }
    : mission)
}

export const cargoObjective: MissionObjective = {
  // La soute sert d'abord la mission qui expire en premier : une même tonne ne compte pas deux fois.
  progressOf(missions, hold) {
    const progress = new Map<number, MissionProgress>()
    const left = new Map((hold ?? []).map(line => [line.symbol, line.count]))
    for (const { id, cargo, readyToTurnIn } of sortMissions(missions)) {
      if (!cargo || readyToTurnIn) continue
      if (hold === null) {
        progress.set(id, { label: `${cargo.needed} ${cargo.name}`, done: false })
        continue
      }
      const aboard = Math.min(left.get(cargo.symbol) ?? 0, cargo.needed - cargo.delivered)
      left.set(cargo.symbol, (left.get(cargo.symbol) ?? 0) - aboard)
      const gathered = cargo.delivered + aboard
      progress.set(id, gathered < cargo.needed
        ? { label: `${gathered} / ${cargo.needed} ${cargo.name}`, done: false }
        : { label: cargo.depot ? 'À déposer' : 'À livrer', done: true })
    }
    return progress
  },
}
