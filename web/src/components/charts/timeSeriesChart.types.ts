// Graphique temporel générique (TimeSeriesChart.vue) : panneaux superposés qui partagent l'axe du temps et le zoom.

// line : courbe reliant les points ; step : courbe en escalier (cumul) ; points : nuage de points ; bars : barres (une par tranche de temps).
export type ChartSeriesKind = 'line' | 'step' | 'points' | 'bars'

// Couleur d'une série : rang dans la palette (0 = bleu, 1 = orange…) ou ton neutre.
export type ChartSeriesColor = 0 | 1 | 2 | 3 | 'muted'

export type ChartSymbol = 'circle' | 'triangle' | 'diamond'

export interface ChartPoint {
  // Horodatage en millisecondes.
  time: number
  value: number
  // Lignes de l'infobulle, texte brut ; la première est mise en gras.
  details: string[]
}

export interface ChartSeries {
  key: string
  label: string
  kind: ChartSeriesKind
  color: ChartSeriesColor
  // Rang du panneau (0 = le plus haut).
  panel: number
  points: ChartPoint[]
  // Taille des points (« points » et marqueurs d'une courbe) ; absent = pas de marqueur sur une courbe.
  symbolSize?: number
  symbol?: ChartSymbol
}

export interface ChartPanel {
  // Titre de l'axe vertical du panneau.
  label: string
  // Part de la hauteur, les panneaux se partagent le total.
  weight: number
  // Axe vertical partant de zéro (barres) ; sinon il se cale sur les valeurs visibles.
  zeroBased?: boolean
}

// Fenêtre visible, en millisecondes.
export interface ChartWindow {
  start: number
  end: number
}
