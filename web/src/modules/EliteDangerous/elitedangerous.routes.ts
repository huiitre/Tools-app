import { itineraryRoutes } from '@/modules/EliteDangerous/itinerary/itinerary.routes'
import { statisticsRoutes } from '@/modules/EliteDangerous/statistics/statistics.routes'
import { settingsRoutes } from '@/modules/EliteDangerous/settings/settings.routes'
import { systemRoutes } from '@/modules/EliteDangerous/system/system.routes'

export const routes = [
  {
    name: 'elite_dangerous',
    path: '/elite_dangerous',
    component: () => import('@/modules/EliteDangerous/EliteDangerous.vue'),
    meta: { requireAuth: true, requireModule: 'elite_dangerous' },
    redirect: { name: 'elite_dangerous_current_system' },
    children: [
      // Ordre des onglets (décision de l'utilisateur) : Système courant en premier.
      ...systemRoutes,
      ...itineraryRoutes,
      ...statisticsRoutes,
      ...settingsRoutes,
    ],
  },
]