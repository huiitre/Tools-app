// Le nom de la route racine doit valoir le code du module (`tools_core.module.code`) : c'est ce
// que teste BurgerNav pour afficher l'entrée de menu.
export const routes = [
  {
    name: 'todolist',
    path: '/todolist',
    component: () => import('@/modules/Todolist/views/TodolistView.vue'),
    meta: { requireAuth: true, requireModule: 'todolist' },
  },
]
