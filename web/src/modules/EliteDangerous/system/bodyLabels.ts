import type { SystemBody } from '@/modules/EliteDangerous/system/types/system.types'

// Libellés français des classes de planètes données par le jeu.
const PLANET_LABELS: Record<string, string> = {
  'Metal rich body': 'Riche en métaux',
  'High metal content body': 'Haute teneur en métaux',
  'Rocky body': 'Rocheux',
  'Icy body': 'Glacé',
  'Rocky ice body': 'Roche et glace',
  'Earthlike body': 'Type Terre',
  'Water world': 'Monde aquatique',
  'Ammonia world': "Monde d'ammoniac",
  'Water giant': "Géante d'eau",
  'Water giant with life': "Géante d'eau avec vie",
  'Gas giant with water based life': 'Géante gazeuse, vie aquatique',
  'Gas giant with ammonia based life': 'Géante gazeuse, vie ammoniaquée',
  'Sudarsky class I gas giant': 'Géante gazeuse classe I',
  'Sudarsky class II gas giant': 'Géante gazeuse classe II',
  'Sudarsky class III gas giant': 'Géante gazeuse classe III',
  'Sudarsky class IV gas giant': 'Géante gazeuse classe IV',
  'Sudarsky class V gas giant': 'Géante gazeuse classe V',
  'Helium rich gas giant': "Géante gazeuse riche en hélium",
  'Helium gas giant': "Géante gazeuse d'hélium",
}

export function starLabel(starClass: string): string {
  if (starClass.startsWith('D')) return `Naine blanche (${starClass})`
  if (starClass === 'N') return 'Étoile à neutrons'
  if (starClass === 'H' || starClass === 'SupermassiveBlackHole') return 'Trou noir'
  if (['L', 'T', 'Y'].includes(starClass)) return `Naine brune (${starClass})`
  return `Étoile ${starClass.replace(/_/g, ' ')}`
}

export function bodyTypeLabel(body: SystemBody): string {
  if (!body.type) return 'Non scanné'
  return body.kind === 'star' ? starLabel(body.type) : PLANET_LABELS[body.type] ?? body.type
}

export function formatLs(ls: number | null): string {
  return ls === null ? '' : `${Math.round(ls).toLocaleString('fr-FR')} ls`
}

export function formatTons(tons: number): string {
  return tons.toLocaleString('fr-FR', { maximumFractionDigits: 1 })
}
