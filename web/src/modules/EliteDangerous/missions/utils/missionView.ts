import type { Mission } from '../types/missions.types'

const MINUTE_MS = 60_000
const URGENT_MINUTES = 120

export interface MissionTimeLeft {
  label: string
  urgent: boolean
}

// À rendre d'abord, puis la première à expirer ; sans date limite en dernier.
export function sortMissions(missions: Mission[]): Mission[] {
  const deadline = (mission: Mission) => mission.expiresAt === null ? Infinity : Date.parse(mission.expiresAt)
  return [...missions].sort((a, b) => {
    if (a.readyToTurnIn !== b.readyToTurnIn) return a.readyToTurnIn ? -1 : 1
    const [first, second] = [deadline(a), deadline(b)]
    return first === second ? 0 : first - second
  })
}

// « 6 j 4 h », « 3 h 05 », « 45 min » ; null sans date limite.
export function missionTimeLeft(expiresAt: string | null, now: number): MissionTimeLeft | null {
  if (expiresAt === null) return null
  const minutes = Math.ceil((Date.parse(expiresAt) - now) / MINUTE_MS)
  if (minutes <= 0) return { label: 'Expirée', urgent: true }
  const hours = Math.floor(minutes / 60)
  const urgent = minutes < URGENT_MINUTES
  if (hours >= 24) return { label: `${Math.floor(hours / 24)} j ${hours % 24} h`, urgent }
  if (hours > 0) return { label: `${hours} h ${String(minutes % 60).padStart(2, '0')}`, urgent }
  return { label: `${minutes} min`, urgent }
}

export function missionProgress(mission: Mission): string | null {
  if (mission.readyToTurnIn) return 'À rendre'
  const targets = mission.targets
  if (!targets) return null
  return targets.destroyed === null
    ? `${targets.needed} cible${targets.needed > 1 ? 's' : ''}`
    : `${targets.destroyed} / ${targets.needed}`
}
