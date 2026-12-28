import type { Component } from 'vue'

// Composants affichables dans un overlay, par clé : un module ajoute ici le sien.
export const overlayComponents: Record<string, () => Promise<Component>> = {
  'core-demo': () => import('./components/OverlayDemo.vue'),
  'elite-itinerary': () => import('@/modules/EliteDangerous/itinerary/overlay/ItineraryOverlay.vue'),
  'elite-shopping-list': () => import('@/modules/EliteDangerous/engineering/overlay/ShoppingListOverlay.vue'),
  'elite-missions': () => import('@/modules/EliteDangerous/missions/overlay/MissionsOverlay.vue'),
  'elite-current-system': () => import('@/modules/EliteDangerous/system/overlay/CurrentSystemOverlay.vue'),
}
