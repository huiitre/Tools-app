// Carte galactique, juste après le tableau de bord.
export const galaxyRoutes = [
  {
    name: 'elite_dangerous_galaxy',
    path: 'galaxy',
    component: () => import('@/modules/EliteDangerous/galaxy/GalaxyPage.vue'),
    meta: { label: 'Carte galactique', icon: 'mdi-map-outline', requireAuth: true },
  },
]
