import { onBeforeUnmount } from 'vue'

type UnsavedCheck = () => string | null

const checks = new Set<UnsavedCheck>()

// Un composant signale ce qui serait perdu en quittant la page (« Projet T9 »), null s'il n'y a rien.
export function useUnsavedWork(check: UnsavedCheck) {
  checks.add(check)
  onBeforeUnmount(() => checks.delete(check))
}

// Première saisie en cours à l'écran : un équipement pas enregistré, sinon une fenêtre ouverte.
export function unsavedWork(): string | null {
  for (const check of checks) {
    const work = check()
    if (work) return work
  }
  const dialog = document.querySelector('[aria-modal="true"], dialog[open]')
  return dialog && `fenêtre « ${dialog.getAttribute('aria-label') ?? 'sans titre'} » ouverte`
}
