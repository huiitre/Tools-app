// Vaisseau piloté, d'après le dernier Loadout.
export interface ShipInfo {
  // Numéro du vaisseau dans la flotte du commandant.
  id: number
  // Nom du modèle (« Mandalay »).
  type: string
  // Nom et immatriculation donnés par le commandant, null s'il n'en a pas mis.
  name: string | null
  ident: string | null
  // Coût du rachat en cas de destruction.
  rebuy: number
  // Portée de saut à vide, réservoir plein.
  maxJumpRangeLy: number
}

// Carburant du vaisseau, en tonnes.
export interface FuelLevel {
  main: number
  // Petit réservoir qui alimente le réacteur.
  reservoir: number
  // Capacité du réservoir principal ; null tant que le jeu ne l'a pas donnée.
  capacity: number | null
}
