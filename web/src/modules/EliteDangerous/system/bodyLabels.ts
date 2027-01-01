import { listText } from '@/modules/EliteDangerous/gameTexts/gameText'
import type { SystemBody } from '@/modules/EliteDangerous/system/types/system.types'

export function starLabel(starClass: string): string {
  if (starClass.startsWith('D')) return `Naine blanche (${starClass})`
  if (starClass === 'N') return 'Étoile à neutrons'
  if (starClass === 'H' || starClass === 'SupermassiveBlackHole') return 'Trou noir'
  if (['L', 'T', 'Y'].includes(starClass)) return `Naine brune (${starClass})`
  return `Étoile ${starClass.replace(/_/g, ' ')}`
}

export function bodyTypeLabel(body: SystemBody): string {
  if (!body.type) return 'Non scanné'
  return body.kind === 'star' ? starLabel(body.type) : listText('planet', body.type)
}

export function formatLs(ls: number | null): string {
  return ls === null ? '' : `${Math.round(ls).toLocaleString('fr-FR')} ls`
}

export function formatTons(tons: number): string {
  return tons.toLocaleString('fr-FR', { maximumFractionDigits: 1 })
}
