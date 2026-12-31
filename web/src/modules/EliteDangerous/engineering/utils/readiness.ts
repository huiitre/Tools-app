import { displayName } from '@/modules/EliteDangerous/shared/utils/displayName'
import type { Readiness, WishlistLine } from '../types/engineering.types'
import { moduleTypeLabel } from './engineeringLabels'

// Valeurs de l'API.
export const READINESS = { ready: 'READY', lacking: 'LACKING', afterLine: 'AFTER_LINE', locked: 'LOCKED' }

const SHOWN_MATERIALS = 3

export interface ReadinessView {
  ready: boolean
  needsTrades: boolean
  text: string
  // Tout ce qui manque, null si le texte le dit déjà en entier.
  detail: string | null
}

// « Prêt », « Faisable jusqu'au grade 4 · manque 5 Micrologiciel intégré modifié »… lines : wishlist, pour nommer le module à faire avant.
export function readinessView(readiness: Readiness, lines: WishlistLine[]): ReadinessView {
  if (readiness.status === READINESS.ready) {
    return { ready: true, needsTrades: readiness.needsTrades, text: readiness.needsTrades ? 'Prêt après échanges' : 'Prêt', detail: null }
  }
  const missing = readiness.missing.map(material => `${material.count} ${displayName(material)}`)
  const hidden = missing.length - SHOWN_MATERIALS
  const shown = missing.slice(0, SHOWN_MATERIALS).join(', ') + (hidden > 0 ? ` et ${hidden} autre${hidden > 1 ? 's' : ''}` : '')
  const parts = [reason(readiness, lines), missing.length > 0 ? `manque ${shown}` : null].filter(part => part !== null)
  return { ready: false, needsTrades: false, text: capitalized(parts.join(' · ')), detail: hidden > 0 ? missing.join(', ') : null }
}

function reason(readiness: Readiness, lines: WishlistLine[]): string | null {
  if (readiness.status === READINESS.locked) return 'ingénieur à débloquer'
  if (readiness.status === READINESS.afterLine) {
    const before = lines.find(line => line.id === readiness.afterLineId)
    return `à faire après ${before ? moduleTypeLabel(before.target) : 'un autre module'}, qui monte l'ingénieur`
  }
  if (readiness.reachableGrade === null) return null
  return `faisable jusqu'au grade ${readiness.reachableGrade}${readiness.needsTrades ? ' après échanges' : ''}`
}

const capitalized = (text: string) => text.charAt(0).toUpperCase() + text.slice(1)
