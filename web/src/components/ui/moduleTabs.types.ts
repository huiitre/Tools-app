// Onglet du sous-menu d'un module : la clé est rendue telle quelle à la sélection (nom de route, clé locale…).
export interface ModuleTab {
  key: string
  label: string
  // Classe d'icône Material Design (« mdi-cog »).
  icon?: string
  disabled?: boolean
}
