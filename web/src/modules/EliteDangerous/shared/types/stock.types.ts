// Objets du jeu et quantités possédées. Dates en ISO, comme le journal.

export interface StockLine {
  symbol: string
  count: number
}

export interface Stock {
  items: StockLine[]
  at: string
}

// Matériau ou marchandise du jeu, le même pour tous ; grade null pour une marchandise, nameFr null s'il n'a jamais été vu en jeu.
export interface GameItem {
  symbol: string
  name: string
  nameFr: string | null
  family: string
  grade: number | null
}
