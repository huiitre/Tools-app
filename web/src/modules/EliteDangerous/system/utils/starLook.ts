// Teinte d'une étoile, pour la dessiner à sa couleur.
export type StarTone = 'blue' | 'white' | 'yellow-white' | 'yellow' | 'orange' | 'red' | 'brown' | 'neutron' | 'dwarf' | 'black'

// Ce que l'étoile change pour le saut : écopable, à éviter ou à surveiller.
export type StarRisk = 'ok' | 'warn' | 'neutron'

export interface StarWord {
  label: string
  risk: StarRisk
}

// Classe du journal : « K », « K_OrangeGiant », « DA », « N », « TTS »…
export function starTone(starClass: string): StarTone {
  const base = starClass.split('_')[0]
  if (base === 'O' || base === 'B' || base.startsWith('W')) return 'blue'
  if (base === 'A') return 'white'
  if (base === 'F') return 'yellow-white'
  if (base === 'G') return 'yellow'
  if (['M', 'C', 'CN', 'CJ', 'CH', 'CHd', 'MS', 'S'].includes(base)) return 'red'
  if (['L', 'T', 'Y'].includes(base)) return 'brown'
  if (base === 'N') return 'neutron'
  if (base === 'H' || base === 'SupermassiveBlackHole') return 'black'
  if (base.startsWith('D')) return 'dwarf'
  return 'orange'
}

export function starWord(starClass: string, scoopable: boolean): StarWord {
  const base = starClass.split('_')[0]
  if (scoopable) return { label: 'Écopable', risk: 'ok' }
  if (base === 'N') return { label: 'Étoile à neutrons', risk: 'neutron' }
  if (base.startsWith('D')) return { label: 'Naine blanche', risk: 'warn' }
  if (base === 'H' || base === 'SupermassiveBlackHole') return { label: 'Trou noir', risk: 'warn' }
  return { label: 'Non écopable', risk: 'warn' }
}

// Lettre affichée sur l'étoile : « K », « D », « N », « W »…
export function starLetter(starClass: string): string {
  return starClass.charAt(0).toUpperCase()
}
