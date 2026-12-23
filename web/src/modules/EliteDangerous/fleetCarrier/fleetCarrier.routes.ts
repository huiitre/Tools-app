export const fleetCarrierRoutes = [
  {
    // Nom repris par la notification de solde bas (API, CarrierBalanceNotifier).
    name: 'elite_dangerous_fleet_carrier',
    path: 'fleet-carrier',
    component: () => import('@/modules/EliteDangerous/fleetCarrier/FleetCarrierPage.vue'),
    meta: { label: 'Fleet carrier', icon: 'mdi-ferry', requireAuth: true },
  },
]
