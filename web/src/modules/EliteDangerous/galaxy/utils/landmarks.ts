// Repères de la carte (choix de l'utilisateur), coordonnées galactiques relevées sur EDSM le 20/12/2026.
export interface Landmark {
  key: string
  label: string
  detail: string
  icon: string
  x: number
  z: number
  // Région galactique (numéro de CodexEntry.Region), relevée sur la carte de klightspeed.
  region: number
}

export const LANDMARKS: Landmark[] = [
  { key: 'sol', label: 'Sol', detail: 'Centre de la bulle', icon: 'mdi-white-balance-sunny', x: 0, z: 0, region: 18 },
  { key: 'colonia', label: 'Colonia', detail: 'Jaques Station', icon: 'mdi-home-city', x: -9530.5, z: 19808.125, region: 9 },
  // Explorer's Anchorage (Stuemeae FG-Y d7561) est à 3,7 al : un seul repère.
  { key: 'sgr-a', label: 'Sagittarius A*', detail: "Trou noir central · Explorer's Anchorage (Stuemeae FG-Y d7561)", icon: 'mdi-circle-double', x: 25.21875, z: 25899.96875, region: 1 },
  { key: 'beagle', label: 'Beagle Point', detail: 'Bout de la galaxie', icon: 'mdi-flag-checkered', x: -1111.5625, z: 65269.75, region: 40 },
  { key: 'heart-soul', label: 'Cœur et Âme', detail: 'Nébuleuses du Cœur et de l\'Âme · Farsight (Heart Sector IR-V b2-0)', icon: 'mdi-heart', x: -5303.78125, z: -5305.40625, region: 33 },
  { key: 'rosette', label: 'Rosette', detail: 'Nébuleuse de la Rosette · New Beginning (Rosette Sector CQ-Y d59)', icon: 'mdi-flower', x: 2345.96875, z: -4752.90625, region: 34 },
  { key: 'ngc-7822', label: 'NGC 7822', detail: 'Gorgon Research Facility (NGC 7822 Sector BQ-Y d12)', icon: 'mdi-flask', x: -2454.1875, z: -1326.0625, region: 33 },
]

// Rayon de la bulle donné par le site officiel, d'avant la colonisation par les joueurs (2025).
export const BUBBLE_RADIUS_LY = 150
