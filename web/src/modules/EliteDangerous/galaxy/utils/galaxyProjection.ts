import { CELL_LY, GRID_ORIGIN } from './galacticRegion'

// Projection de la carte de klightspeed : galaxie vue de dessus, 2 048 px d'une case de la grille des régions chacun,
// z vers le haut.
const MAP_SIZE_LY = 2048 * CELL_LY

// Position sur la carte en fraction de sa largeur et de sa hauteur (0 à 1), depuis le coin haut gauche.
export interface MapPoint {
  left: number
  top: number
}

export function galaxyToMap(x: number, z: number): MapPoint {
  return { left: (x - GRID_ORIGIN.x) / MAP_SIZE_LY, top: 1 - (z - GRID_ORIGIN.z) / MAP_SIZE_LY }
}

// Longueur en années-lumière en fraction de la largeur de la carte.
export function lyToMap(ly: number): number {
  return ly / MAP_SIZE_LY
}
