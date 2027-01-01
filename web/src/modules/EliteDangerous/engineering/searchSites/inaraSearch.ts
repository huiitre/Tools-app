const SEARCH_URL = 'https://inara.cz/elite/nearest-outfitting/'

// Recherche d'équipement d'Inara autour d'un système, grande plateforme exigée. ids : symbole d'un module → son numéro chez Inara.
// Null si Inara ne connaît aucun des modules. fleetCarriers : pour un module qu'aucune station ne vend.
export function inaraSearchUrl(symbols: string[], ids: Record<string, number>, system: string, fleetCarriers: boolean): string | null {
  const known = symbols.filter(symbol => symbol in ids)
  if (known.length === 0) return null
  const query = new URLSearchParams({ formbrief: '1', ps1: system, pi18: '3' })
  known.forEach(symbol => query.append('pa3[]', String(ids[symbol])))
  if (!fleetCarriers) query.append('pi2', '1')
  return `${SEARCH_URL}?${query}`
}
