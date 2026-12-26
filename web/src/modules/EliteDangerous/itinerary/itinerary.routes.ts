export const itineraryRoutes = [
  {
    name: 'elite_dangerous_itinerary',
    path: 'itineraries',
    component: () => import('@/modules/EliteDangerous/itinerary/ItineraryPage.vue'),
    meta: { label: 'Itinéraires planifiés', icon: 'mdi-map-marker-path', requireAuth: true, pageWidth: 'full' },
  },
]