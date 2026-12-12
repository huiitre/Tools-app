// Route chargée par les fenêtres d'overlay (process hôte) : jamais affichée dans l'application elle-même.
export const routes = [
  {
    name: 'Overlay',
    path: '/overlay/:id',
    component: () => import('./views/OverlayView.vue'),
    meta: { requireAuth: false, standalone: true, overlay: true },
  },
]
