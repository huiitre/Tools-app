// Largeurs mesurées à l'écran, en pixels, espace entre deux onglets compris.
export interface ModuleTabsWidths {
  tabs: number[]
  // Bouton « Plus », flèche comprise.
  more: number
  // Flèche seule, ajoutée au nom de l'onglet ouvert quand il est dans le menu.
  chevron: number
}

const totalWidth = (widths: number[]): number => widths.reduce((sum, width) => sum + width, 0)

// Nombre d'onglets affichés dans la barre ; les suivants vont dans le menu « Plus ». activeIndex : -1 sans onglet ouvert.
export function countVisibleTabs(widths: ModuleTabsWidths, activeIndex: number, available: number): number {
  if (totalWidth(widths.tabs) <= available) return widths.tabs.length

  for (let count = widths.tabs.length - 1; count > 0; count--) {
    // L'onglet ouvert, s'il est dans le menu, donne son nom au bouton.
    const button = activeIndex >= count ? widths.tabs[activeIndex]! + widths.chevron : widths.more
    if (totalWidth(widths.tabs.slice(0, count)) + button <= available) return count
  }
  return 0
}
