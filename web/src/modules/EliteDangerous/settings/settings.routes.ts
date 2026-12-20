// Paramètres du module, toujours le dernier onglet du sous-menu.
export const settingsRoutes = [
  {
    name: 'elite_dangerous_settings',
    path: 'settings',
    component: () => import('@/modules/EliteDangerous/settings/EliteSettingsPage.vue'),
    meta: { label: 'Paramètres', icon: 'mdi-cog-outline', requireAuth: true },
  },
]
