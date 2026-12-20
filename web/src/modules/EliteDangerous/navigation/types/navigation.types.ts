export interface StarSystem {
  // Identifiant unique du jeu, le même que l'id64 de Spansh et d'EDSM.
  id64: number
  name: string
  // Coordonnées galactiques, en années-lumière.
  x: number
  y: number
  z: number
}

export interface SystemArrival {
  system: StarSystem
  // Date ISO, en UTC.
  arrivedAt: string
  // false : arrivée passée, retrouvée au démarrage de Tools. Ne déclencher aucune action dessus.
  live: boolean
}

// Planète ou lune dont le commandant est proche, ou sur laquelle il est posé.
export interface NearbyBody {
  // Numéro de l'astre dans son système.
  bodyId: number
  name: string
}

// Station, avant-poste ou carrier où le vaisseau est amarré.
export interface DockedStation {
  marketId: number
  name: string
  type: string
  // Services de la station (« vistagenomics », « exploration »…).
  services: string[]
}

// Prochain saut sélectionné dans le jeu.
export interface JumpTarget {
  id64: number
  name: string
  starClass: string
  // Sauts restants sur la route tracée, celui-ci compris ; null si le jeu ne l'indique pas.
  remainingJumps: number | null
}
