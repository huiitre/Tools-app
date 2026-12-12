import type { Component } from 'vue'

// Composants affichables dans un overlay, par clé : un module ajoute ici le sien.
export const overlayComponents: Record<string, () => Promise<Component>> = {
  'core-demo': () => import('./components/OverlayDemo.vue'),
  'elite-r2r': () => import('@/modules/EliteDangerous/r2r/overlay/R2rOverlay.vue'),
}
