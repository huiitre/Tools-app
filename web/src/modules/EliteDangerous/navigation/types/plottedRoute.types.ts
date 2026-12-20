// Route tracée dans le jeu (carte galactique), du système de départ à la destination.
export interface PlottedRoute {
  steps: RouteStep[]
}

export interface RouteStep {
  id64: number
  name: string
  starClass: string
  // Coordonnées galactiques, en années-lumière.
  x: number
  y: number
  z: number
}

// Ce que le commandant doit savoir avant de sauter.
export interface NextJump {
  name: string
  starClass: string
  // Étoile où l'on peut écoper du carburant.
  scoopable: boolean
  // Sauts restants jusqu'à la destination, celui-ci compris ; null sans route tracée.
  remainingJumps: number | null
  isLastJump: boolean
  // Fin de la route tracée ; null sans route.
  destination: string | null
  destinationStarClass: string | null
  // Longueur de ce saut, depuis le système courant ; null sans route.
  jumpLy: number | null
  // Distance restante en suivant la route, depuis le système courant ; null sans route.
  remainingLy: number | null
  // Deux étapes après ce saut, destination exclue.
  upcoming: RouteStep[]
  // Toutes les étapes restantes, cible et destination comprises ; vide hors de la route.
  ahead: RouteStep[]
}
