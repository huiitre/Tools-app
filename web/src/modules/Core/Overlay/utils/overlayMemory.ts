// Overlays laissés ouverts, retenus sur le poste : Tools les rouvre à son lancement et après un rafraîchissement.

const key = (id: string) => `overlay-open:${id}`

// content : ce que l'overlay montrait (ex. identifiant de l'itinéraire), rendu tel quel à la réouverture.
export function rememberOverlay(id: string, content: string): void {
  localStorage.setItem(key(id), content)
}

export function forgetOverlay(id: string): void {
  localStorage.removeItem(key(id))
}

export function rememberedOverlay(id: string): string | null {
  return localStorage.getItem(key(id))
}
