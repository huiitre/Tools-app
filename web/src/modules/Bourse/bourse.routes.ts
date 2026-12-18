import type { RouteRecordRaw } from 'vue-router'

// Le nom de la route racine doit valoir le code du module : BurgerNav s'en sert pour afficher l'entrée.
export const routes: RouteRecordRaw[] = [
  {
    path: '/bourse',
    name: 'bourse',
    component: () => import('./views/BourseView.vue'),
    meta: { requireAuth: true, requireModule: 'bourse' },
  },
]
