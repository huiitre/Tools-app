import regionMapFile from '../data/regionMap.json'

// Région galactique d'une position, d'après la grille de klightspeed (EliteDangerousRegionMap, MIT) : 2 048 × 2 048
// cases de 4 096 / 83 al, chaque ligne codée par plages [longueur, région], de z minimal à z maximal. Numéros de
// CodexEntry.Region ; 0 = hors de la galaxie.
export const GRID_ORIGIN = { x: -49985, y: -40985, z: -24105 }
export const CELL_LY = 4096 / 83

const regionMap = (regionMapFile as unknown as { regionmap: [number, number][][] }).regionmap

export function regionAt(x: number, z: number): number {
  const column = Math.floor((x - GRID_ORIGIN.x) / CELL_LY)
  const row = Math.floor((z - GRID_ORIGIN.z) / CELL_LY)
  if (column < 0 || row < 0 || row >= regionMap.length) return 0
  let start = 0
  for (const [length, region] of regionMap[row]) {
    if (column < start + length) return region
    start += length
  }
  return 0
}

// Région comme le jeu la donne (journal, codex) : celle du coin de la case de génération (« boxel ») du système, lu dans
// son identifiant (SystemAddress), et pas celle de sa position exacte. Les deux diffèrent près d'une frontière.
export function regionOfSystem(systemAddress: number): number {
  // Les 3 bits de poids faible donnent la taille de la case : 10 al × 2^masse.
  const massCode = systemAddress % 8
  const xDiv = 2 ** (30 - massCode * 2)
  const zDiv = 2 ** 3
  // Divisions plutôt que décalages : un SystemAddress dépasse les 32 bits des opérateurs binaires de JavaScript.
  const field = (value: number, bits: number) => (Math.floor(value) % 2 ** (bits - massCode)) * 2 ** massCode * 10
  const x = field(systemAddress / xDiv, 14) + GRID_ORIGIN.x
  const z = field(systemAddress / zDiv, 14) + GRID_ORIGIN.z
  return regionAt(x, z)
}
