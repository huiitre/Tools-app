export const systemRoutes = [
  {
    name: 'elite_dangerous_current_system',
    path: 'current-system',
    component: () => import('@/modules/EliteDangerous/system/CurrentSystemPage.vue'),
    meta: { label: 'Système courant', icon: 'mdi-orbit', requireAuth: true },
  },
]
