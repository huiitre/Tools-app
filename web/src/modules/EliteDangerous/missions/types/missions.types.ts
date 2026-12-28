export interface MissionDestination {
  system: string
  // Vide pour un système à rejoindre sans station précise.
  station: string | null
}

// Mission de massacre : cibles d'une faction à abattre.
export interface MissionTargets {
  faction: string
  needed: number
  // null : le jeu n'écrit rien qui permette de compter (drones de surface).
  destroyed: number | null
}

export interface Mission {
  id: number
  title: string
  // null : acceptée hors des journaux lus, le jeu ne redonne alors que son identifiant et son type.
  faction: string | null
  destination: MissionDestination | null
  // null : sans date limite.
  expiresAt: string | null
  reward: number | null
  targets: MissionTargets | null
  // Objectif rempli : il ne reste qu'à se faire payer.
  readyToTurnIn: boolean
}

// Missions encore en cours d'après le jeu, à la connexion.
export interface MissionCheck {
  active: Mission[]
  readyIds: number[]
}
