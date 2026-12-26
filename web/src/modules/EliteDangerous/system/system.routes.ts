export const systemRoutes = [
  {
    name: 'elite_dangerous_current_system',
    path: 'current-system',
    component: () => import('@/modules/EliteDangerous/system/CurrentSystemPage.vue'),
    meta: { label: 'Tableau de bord', icon: 'mdi-view-dashboard', requireAuth: true, pageWidth: 'wide' },
  },
]
