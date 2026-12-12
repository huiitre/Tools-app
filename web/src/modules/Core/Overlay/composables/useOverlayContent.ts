// Pour un composant affiché dans un overlay : renvoie un événement au module qui l'a ouvert, ou copie un texte.
export function useOverlayContent() {
  function emit(name: string, payload?: unknown): void {
    window.overlay?.emit(name, payload === undefined ? undefined : JSON.parse(JSON.stringify(payload)))
  }

  function copy(text: string): void {
    window.overlay?.copy(text)
  }

  return { emit, copy }
}
