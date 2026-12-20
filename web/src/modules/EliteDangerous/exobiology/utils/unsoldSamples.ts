import type { SoldSample, UnsoldReminder, UnsoldSample } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'
import type { DockedStation } from '@/modules/EliteDangerous/navigation/types/navigation.types'
import { payout } from './bioPredict'

const VISTA_GENOMICS = 'vistagenomics'

// Chaque espèce vendue retire une analyse de la liste : par symbole (identique dans toutes les langues), sinon par nom ;
// parmi celles qui correspondent, d'abord celle dont le ×5 attendu correspond à la vente.
export function sellSamples(unsold: UnsoldSample[], sold: SoldSample[]): UnsoldSample[] {
  const remaining = [...unsold]
  for (const sale of sold) {
    const bySymbol = (sample: UnsoldSample) => sale.speciesSymbol !== '' && sample.speciesSymbol.toLowerCase() === sale.speciesSymbol.toLowerCase()
    const byName = (sample: UnsoldSample) => sample.species.toLowerCase() === sale.speciesLabel.toLowerCase()
    const index = matching(remaining, sale.bonus, bySymbol) ?? matching(remaining, sale.bonus, byName)
    if (index !== null) remaining.splice(index, 1)
  }
  return remaining
}

function matching(samples: UnsoldSample[], bonus: boolean, matches: (sample: UnsoldSample) => boolean): number | null {
  const sameBonus = samples.findIndex(sample => matches(sample) && sample.bonusExpected === bonus)
  const any = sameBonus >= 0 ? sameBonus : samples.findIndex(matches)
  return any >= 0 ? any : null
}

export function unsoldTotal(samples: UnsoldSample[]): number {
  return samples.reduce((total, sample) => total + payout(sample.value, sample.bonusExpected), 0)
}

// À quai d'une station qui achète les données d'exobiologie, s'il y a quelque chose à vendre.
export function unsoldReminder(station: DockedStation | null, samples: UnsoldSample[]): UnsoldReminder | null {
  if (!station?.services.includes(VISTA_GENOMICS) || samples.length === 0) return null
  return { count: samples.length, total: unsoldTotal(samples) }
}
