// Un sous-onglet par type de recherche, chacun à son adresse. Le premier s'ouvre par défaut.
export const searchRoutes = [
  {
    name: 'elite_dangerous_search',
    path: 'search',
    component: () => import('@/modules/EliteDangerous/search/SearchPage.vue'),
    redirect: { name: 'elite_dangerous_search_bodies' },
    meta: { label: 'Recherche', icon: 'mdi-magnify', requireAuth: true, pageWidth: 'wide' },
    children: [
      {
        // ?search=<code> : ouvre une recherche système et la lance (boutons du site).
        name: 'elite_dangerous_search_bodies',
        path: 'bodies',
        component: () => import('@/modules/EliteDangerous/search/BodySearchPage.vue'),
        meta: { label: 'Corps célestes', icon: 'mdi-earth', requireAuth: true },
      },
      {
        name: 'elite_dangerous_search_systems',
        path: 'systems',
        component: () => import('@/modules/EliteDangerous/search/SystemSearchPage.vue'),
        meta: { label: 'Systèmes', icon: 'mdi-star-four-points-outline', requireAuth: true },
      },
      {
        name: 'elite_dangerous_search_travel',
        path: 'travel',
        component: () => import('@/modules/EliteDangerous/search/travel/TravelPlannerPage.vue'),
        meta: { label: 'Trajet', icon: 'mdi-map-marker-path', requireAuth: true },
      },
      {
        name: 'elite_dangerous_search_carrier',
        path: 'fleet-carrier',
        component: () => import('@/modules/EliteDangerous/fleetCarrier/CarrierPlannerPage.vue'),
        meta: { label: 'Fleet carrier', icon: 'mdi-ferry', requireAuth: true },
      },
      {
        name: 'elite_dangerous_search_powerplay',
        path: 'powerplay',
        component: () => import('@/modules/EliteDangerous/powerplay/PowerplayPage.vue'),
        meta: { label: 'Powerplay', icon: 'mdi-flag-outline', requireAuth: true },
      },
    ],
  },
]
