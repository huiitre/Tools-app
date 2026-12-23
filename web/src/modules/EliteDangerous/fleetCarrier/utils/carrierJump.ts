import type { CarrierJump, CarrierPosition } from '../types/fleetCarrier.types'

// Déroulé d'un saut de carrier, déduit de l'heure de départ ; le jeu n'écrit l'arrivée que si le commandant est à bord.
export type CarrierJumpPhase = 'ready' | 'scheduled' | 'lockdown' | 'jumping' | 'cooldown' | 'unconfirmed'

export interface CarrierJumpProgress {
  phase: CarrierJumpPhase
  // Temps restant avant la phase suivante ; null sans décompte.
  remainingMs: number | null
}

// Décollage et appontage fermés avant le départ (Elite Nexus : 3 min 20).
const LOCKDOWN_MS = 200_000
// Durée du saut tant que l'arrivée n'est pas connue (relevée dans le journal : 51 à 63 s).
const JUMP_MS = 60_000
// Nouveau saut possible 5 min après le départ (plus petit écart relevé dans le journal : 5 min 44).
const COOLDOWN_END_MS = 300_000

export const PHASE_LABELS: Record<CarrierJumpPhase, string> = {
  ready: 'Prêt à sauter',
  scheduled: 'Saut programmé',
  lockdown: 'Verrouillage : appontage fermé',
  jumping: 'Saut en cours',
  cooldown: 'Arrivé, attente avant le prochain saut',
  unconfirmed: 'Arrivée à confirmer au prochain lancement du jeu',
}

export const PHASE_COLORS: Record<CarrierJumpPhase, string> = {
  ready: '#2fae76',
  scheduled: '#5fa8e8',
  lockdown: '#e8903a',
  jumping: '#a87be8',
  cooldown: '#5fa8e8',
  unconfirmed: '#999',
}

export interface JumpTarget {
  label: string
  // Système à copier ; null si aucun saut n'est prévu ensuite.
  systemName: string | null
}

// Phrase de l'overlay : le saut demandé tant qu'il n'est pas fini, sinon l'étape suivante de l'itinéraire.
export function jumpTarget(phase: CarrierJumpPhase, jump: CarrierJump | null, nextSystem: string | null): JumpTarget {
  const requested = jump?.systemName ?? null
  switch (phase) {
    case 'scheduled': return { label: 'Saut programmé vers', systemName: requested }
    case 'lockdown': return { label: 'Appontage fermé, saut vers', systemName: requested }
    case 'jumping': return { label: 'Saut en cours vers', systemName: requested }
    case 'unconfirmed': return { label: 'Arrivée à confirmer à', systemName: requested }
    case 'cooldown': return nextSystem ? { label: 'Attente avant le saut vers', systemName: nextSystem } : { label: PHASE_LABELS.cooldown, systemName: null }
    case 'ready': return { label: nextSystem ? 'Prêt à sauter vers' : PHASE_LABELS.ready, systemName: nextSystem }
  }
}

export function carrierJumpProgress(jump: CarrierJump | null, position: CarrierPosition | null, now: number): CarrierJumpProgress {
  if (!jump || jump.cancelled) return { phase: 'ready', remainingMs: null }
  const departure = Date.parse(jump.departsAt)
  if (now < departure - LOCKDOWN_MS) return { phase: 'scheduled', remainingMs: departure - now }
  if (now < departure) return { phase: 'lockdown', remainingMs: departure - now }
  if (!jump.arrivedAt && now < departure + JUMP_MS) return { phase: 'jumping', remainingMs: departure + JUMP_MS - now }
  if (now < departure + COOLDOWN_END_MS) return { phase: 'cooldown', remainingMs: departure + COOLDOWN_END_MS - now }
  // Position plus récente que la demande : le carrier est bien arrivé, là ou ailleurs.
  const arrived = Boolean(jump.arrivedAt) || position !== null && (position.systemAddress === jump.systemAddress || Date.parse(position.at) > Date.parse(jump.at))
  return { phase: arrived ? 'ready' : 'unconfirmed', remainingMs: null }
}

// « 14:32 », « 1:02:05 ».
export function formatCountdown(ms: number): string {
  const total = Math.ceil(ms / 1000)
  const hours = Math.floor(total / 3600)
  const minutes = Math.floor(total / 60) % 60
  const seconds = String(total % 60).padStart(2, '0')
  return hours > 0 ? `${hours}:${String(minutes).padStart(2, '0')}:${seconds}` : `${minutes}:${seconds}`
}
