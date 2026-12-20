// Statistiques du module, avant-dernier onglet (juste avant Paramètres).
export const statisticsRoutes = [
  {
    name: 'elite_dangerous_statistics',
    path: 'statistics',
    component: () => import('@/modules/EliteDangerous/statistics/StatisticsPage.vue'),
    meta: { label: 'Statistiques', icon: 'mdi-chart-line', requireAuth: true },
  },
]
