// Historique d'exobiologie lu dans l'API (GET /elite-dangerous/exobiology/history).
export type ExobioScanType = 'Log' | 'Sample' | 'Analyse'

export interface ExobioSampleEntry {
  sampledAt: string
  scanType: ExobioScanType
  commanderName: string
  speciesName: string
  variantName: string
  systemName: string | null
  bodyName: string | null
  // Valeur de base, sans le bonus.
  expectedValue: number
  bonusExpected: boolean
}

// Une vente entière, montant réel bonus compris.
export interface ExobioSaleEntry {
  soldAt: string
  commanderName: string
  stationName: string | null
  speciesCount: number
  total: number
}

export interface ExobioDeathEntry {
  diedAt: string
  commanderName: string
  lostCount: number
  lostExpectedValue: number
}

export interface ExobioHistory {
  samples: ExobioSampleEntry[]
  sales: ExobioSaleEntry[]
  deaths: ExobioDeathEntry[]
}

// Taille des barres « prélevé par … », choisie selon la largeur de la fenêtre visible.
export type ExobioBucketSize = 'hour' | 'day' | 'month'

// Totaux de la fenêtre visible.
export interface ExobioTotals {
  sampled: number
  analyses: number
  sold: number
  sales: number
  lost: number
  deaths: number
  // Heures (pleines, locales) avec au moins un prélèvement, Log et Sample compris.
  activeHours: number
  // Jours (locaux) avec au moins une analyse.
  activeDays: number
}
