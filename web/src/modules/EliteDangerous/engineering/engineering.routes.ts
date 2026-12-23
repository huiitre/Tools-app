export const engineeringRoutes = [
  {
    name: 'elite_dangerous_engineering',
    path: 'engineering',
    component: () => import('@/modules/EliteDangerous/engineering/EngineeringPage.vue'),
    meta: { label: 'Ingénierie', icon: 'mdi-wrench', requireAuth: true },
  },
]
