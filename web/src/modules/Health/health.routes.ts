import type { RouteRecordRaw } from 'vue-router'

// Le nom de la route racine doit valoir le code du module : BurgerNav s'en sert pour afficher l'entrée.
export const routes: RouteRecordRaw[] = [
  {
    name: 'health',
    path: '/health',
    component: () => import('./Health.vue'),
    meta: { requireAuth: true, requireModule: 'health' },
    redirect: { name: 'health_weight' },
    children: [
      {
        name: 'health_weight',
        path: 'poids',
        component: () => import('./weightLogs/WeightPage.vue'),
        meta: { label: 'Poids', icon: 'mdi-scale-bathroom' },
      },
      {
        name: 'health_meals',
        path: 'repas',
        component: () => import('./meals/MealsPage.vue'),
        meta: { label: 'Repas', icon: 'mdi-silverware-fork-knife' },
      },
      {
        name: 'health_tracking',
        path: 'suivi',
        component: () => import('./tracking/TrackingPage.vue'),
        meta: { label: 'Suivi', icon: 'mdi-chart-line' },
      },
    ],
  },
]
