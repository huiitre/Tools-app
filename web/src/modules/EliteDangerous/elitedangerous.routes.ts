import { itineraryRoutes } from '@/modules/EliteDangerous/itinerary/itinerary.routes'
import { searchRoutes } from '@/modules/EliteDangerous/search/search.routes'
import { fleetCarrierRoutes } from '@/modules/EliteDangerous/fleetCarrier/fleetCarrier.routes'
import { engineeringRoutes } from '@/modules/EliteDangerous/engineering/engineering.routes'
import { statisticsRoutes } from '@/modules/EliteDangerous/statistics/statistics.routes'
import { settingsRoutes } from '@/modules/EliteDangerous/settings/settings.routes'
import { systemRoutes } from '@/modules/EliteDangerous/system/system.routes'
import { galaxyRoutes } from '@/modules/EliteDangerous/galaxy/galaxy.routes'

export const routes = [
  {
    name: 'elite_dangerous',
    path: '/elite_dangerous',
    component: () => import('@/modules/EliteDangerous/EliteDangerous.vue'),
    meta: { requireAuth: true, requireModule: 'elite_dangerous' },
    redirect: { name: 'elite_dangerous_current_system' },
    children: [
      // Ordre des onglets (décision de l'utilisateur) : tableau de bord, fleet carrier, puis carte galactique.
      ...systemRoutes,
      ...fleetCarrierRoutes,
      ...galaxyRoutes,
      ...searchRoutes,
      ...itineraryRoutes,
      ...engineeringRoutes,
      ...statisticsRoutes,
      ...settingsRoutes,
    ],
  },
]