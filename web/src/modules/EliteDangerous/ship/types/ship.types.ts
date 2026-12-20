// Carburant du vaisseau, en tonnes.
export interface FuelLevel {
  main: number
  // Petit réservoir qui alimente le réacteur.
  reservoir: number
  // Capacité du réservoir principal ; null tant que le jeu ne l'a pas donnée.
  capacity: number | null
}
