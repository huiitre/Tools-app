// Échelles de rang de l'événement Rank, dans l'ordre d'affichage.
export type RankKind = 'Explore' | 'Exobiologist' | 'Combat' | 'Trade' | 'Soldier' | 'CQC' | 'Federation' | 'Empire'

export interface CommanderRank {
  kind: RankKind
  // Rang atteint (0 = premier rang de l'échelle).
  rank: number
  // Progression vers le rang suivant, en %, null tant que le jeu ne l'a pas donnée.
  progress: number | null
}

// Open, Solo ou Group (groupe privé), tel que LoadGame l'écrit.
export type GameMode = 'Open' | 'Solo' | 'Group'

export interface CommanderState {
  // Identifiant Frontier : un même compte Tools peut jouer plusieurs commandants.
  fid: string
  name: string
  // Solde en crédits, null avant le chargement de la partie.
  credits: number | null
  gameMode: GameMode | null
  // Nom du groupe privé, en mode Group seulement.
  group: string | null
  ranks: CommanderRank[]
  // Horodatage du chargement de la partie : un Status.json plus ancien appartient à la session précédente.
  sessionStartedAt: string
}
