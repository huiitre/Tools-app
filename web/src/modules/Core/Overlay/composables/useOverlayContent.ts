// Pour un composant affiché dans un overlay : renvoie un événement (clic, case cochée…) au module qui l'a ouvert.
export function useOverlayContent() {
  function emit(name: string, payload?: unknown): void {
    window.overlay?.emit(name, payload === undefined ? undefined : JSON.parse(JSON.stringify(payload)))
  }

  return { emit }
}
