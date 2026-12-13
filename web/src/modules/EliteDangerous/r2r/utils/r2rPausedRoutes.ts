// Routes dont l'utilisateur a arrêté le suivi : retenues sur ce poste, même après un redémarrage de Tools.

const STORAGE_KEY = 'r2r_paused_routes'

function readPausedRoutes(): string[] {
  try {
    const ids: unknown = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? '[]')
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
}
