// Routes dont l'utilisateur a arrêté le suivi : retenues sur ce poste, même après un redémarrage de Tools.

const STORAGE_KEY = 'itinerary_paused_routes'
// shortcut: clé d'avant le renommage de Road to Riches (19/12/2026), à retirer une fois Tools ouvert sur chaque poste.
const LEGACY_STORAGE_KEY = 'r2r_paused_routes'

function readPausedRoutes(): string[] {
  try {
    const saved = localStorage.getItem(STORAGE_KEY) ?? localStorage.getItem(LEGACY_STORAGE_KEY) ?? '[]'
    const ids: unknown = JSON.parse(saved)
    return Array.isArray(ids) ? ids.filter(id => typeof id === 'string') : []
  } catch {
    return []
  }
}

export function isRoutePaused(id: string): boolean {
  return readPausedRoutes().includes(id)
}

export function setRoutePaused(id: string, paused: boolean): void {
  const ids = readPausedRoutes().filter(other => other !== id)
  if (paused) ids.push(id)
  localStorage.setItem(STORAGE_KEY, JSON.stringify(ids))
  localStorage.removeItem(LEGACY_STORAGE_KEY)
}
