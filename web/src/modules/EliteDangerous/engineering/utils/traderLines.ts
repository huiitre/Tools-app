import type { MaterialTrade } from '../types/engineering.types'

// Lignes de l'interface des courtiers, par catégorie des données de référence ; celles des bruts n'ont qu'un numéro.
const LINE_LABELS: Record<string, string> = {
  Alloys: 'Alliages',
  Capacitors: 'Condensateurs',
  Chemical: 'Chimie',
  Composite: 'Composites',
  Conductive: 'Conducteurs',
  Crystals: 'Cristaux',
  Heat: 'Chaleur',
  'Mechanical Components': 'Mécanique',
  Shielding: 'Protection',
  Thermic: 'Thermique',
  'Data Archives': "Données d'analyse",
  'Emission Data': "Données d'émissions",
  'Encoded Firmware': 'Micrologiciels',
  'Encryption Files': 'Cryptage',
  'Shield Data': 'Données de bouclier',
  'Wake Scans': 'Sillages',
}

export function traderLineLabel(category: string): string {
  return LINE_LABELS[category] ?? `Cat. ${category}`
}

// Ligne de chaque matériau d'un échange ; celui à donner précise s'il est sur la même.
export function tradeLines({ receive, give }: MaterialTrade): { receive: string; give: string } {
  const same = receive.category === give.category
  return { receive: traderLineLabel(receive.category), give: same ? `${traderLineLabel(give.category)} · même ligne` : traderLineLabel(give.category) }
}
