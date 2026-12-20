import type { CurrentSystem, SystemBody } from '@/modules/EliteDangerous/system/types/system.types'
import type { BodyExobiology, BodyFacts, ExobioLine, SystemStar } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'
import { expectedValue, firstLoggedBonusLikely, payout, predict, resolveParentStars } from './bioPredict'
import { findSpecies, JOURNAL_ATM_PA, JOURNAL_G_MS2, speciesInGenus } from './exobioKnowledge'
import { regionOfSystem } from '@/modules/EliteDangerous/galaxy/utils/galacticRegion'

// Exobiologie d'un astre : espèces scannées au sol, puis prédictions pour les genres qui restent.

function systemStars(system: CurrentSystem): SystemStar[] {
  const stars: SystemStar[] = []
  for (const body of system.bodies) {
    if (body.kind !== 'star' || !body.type) continue
    stars.push({
      bodyId: body.bodyId,
      parent: body.details?.parents[0] ?? null,
      distanceLs: body.distanceLs ?? 0,
      facts: { starType: body.type, luminosity: body.details?.luminosity ?? null },
    })
  }
  return stars
}

export function bodyFacts(system: CurrentSystem, body: SystemBody): BodyFacts | null {
  const details = body.details
  if (!details || body.kind !== 'planet' || !body.type) return null
  const stars = systemStars(system)
  return {
    planetClass: body.type,
    atmosphereType: details.atmosphereType,
    atmosphere: details.atmosphere,
    atmosphereComposition: details.atmosphereComposition,
    gravityG: details.gravity !== null ? details.gravity / JOURNAL_G_MS2 : null,
    temperatureK: details.temperatureK,
    pressureAtm: details.pressure !== null ? details.pressure / JOURNAL_ATM_PA : null,
    volcanism: details.volcanism,
    landable: body.landable,
    materials: details.materials,
    parentStars: resolveParentStars(details.parents, stars),
    distanceFromArrivalLs: body.distanceLs ?? 0,
    systemName: system.name,
    starPos: system.starPos,
    // Région comme le jeu la calcule (case du système), numéro de CodexEntry.Region.
    region: String(regionOfSystem(system.id64)),
    bioSignalCount: body.biologicalSignals > 0 ? body.biologicalSignals : null,
    systemStars: stars.map(star => star.facts),
    systemBodyClasses: system.bodies.filter(item => item.kind === 'planet' && item.type).map(item => item.type as string),
    orbitalPeriodS: details.orbitalPeriodS,
    nearNebula: null,
  }
}

// excludedSpecies : espèces décochées par le commandant, retirées des prédictions et du total (une espèce scannée reste).
export function bodyExobiology(system: CurrentSystem, body: SystemBody, excludedSpecies: string[] = []): BodyExobiology | null {
  if (body.biologicalSignals === 0 && body.organics.length === 0) return null
  const lines: ExobioLine[] = []
  const masked: ExobioLine[] = []
  const sampledGenera: string[] = []

  for (const organic of body.organics) {
    const species = findSpecies(organic.species)
    if (species) sampledGenera.push(species.genus)
  }
  const bonus = firstLoggedBonusLikely(body.details?.wasFootfalled ?? null, system.populated, null)

  for (const organic of body.organics) {
    const species = findSpecies(organic.species)
    const lineBonus = bonus && organic.wasLogged !== true
    const value = payout(species?.value ?? 0, lineBonus)
    lines.push({
      genus: species?.genus ?? organic.speciesLabel.split(' ')[0],
      species: species?.name ?? organic.speciesLabel,
      state: organic.samples >= 3 ? 'analysed' : 'sampled',
      likelihood: 1,
      payout: value,
      expectedValue: value,
      colour: organic.variantLabel && organic.variantLabel.includes(' - ') ? organic.variantLabel.split(' - ')[1] : null,
      samples: organic.samples,
      bonus: lineBonus,
    })
  }

  const facts = bodyFacts(system, body)
  if (facts) {
    const genera = body.genera.map(genus => genus.symbol)
    for (const prediction of predict(facts, genera)) {
      // Un genre déjà scanné au sol n'a plus rien à prédire.
      if (sampledGenera.includes(prediction.genus)) continue
      const target = excludedSpecies.includes(prediction.species) ? masked : lines
      target.push({
        genus: prediction.genus,
        species: prediction.species,
        state: prediction.confirmedGenus ? 'confirmed' : 'probable',
        likelihood: prediction.likelihood,
        payout: payout(prediction.value, bonus),
        expectedValue: expectedValue(prediction, bonus),
        colour: prediction.variant,
        samples: 0,
        bonus,
      })
    }
  }

  lines.sort((a, b) => b.expectedValue - a.expectedValue || b.likelihood - a.likelihood)
  return {
    lines,
    maskedFavourites: maskedFavourites(lines, masked, excludedSpecies),
    signals: body.biologicalSignals,
  }
}

// Par genre, l'espèce masquée par le filtre la plus probable, quand elle l'est plus que les espèces visibles du genre.
// Genre dont aucune espèce n'est cochée : rien, le commandant l'a écarté.
export function maskedFavourites(visible: ExobioLine[], masked: ExobioLine[], excludedSpecies: string[]): ExobioLine[] {
  const favourites: ExobioLine[] = []
  for (const line of masked) {
    const genusChecked = speciesInGenus(line.genus).some(species => !excludedSpecies.includes(species.name))
    if (!genusChecked) continue
    const best = favourites.find(favourite => favourite.genus === line.genus)
    if (best && best.likelihood >= line.likelihood) continue
    const visibleLikelihood = Math.max(0, ...visible.filter(item => item.genus === line.genus).map(item => item.likelihood))
    if (line.likelihood <= visibleLikelihood) continue
    if (best) favourites.splice(favourites.indexOf(best), 1)
    favourites.push(line)
  }
  return favourites
}

// Exobiologie de tous les astres du système qui en ont, par identifiant d'astre.
export function systemExobiology(system: CurrentSystem | null, excludedSpecies: string[] = []): Record<number, BodyExobiology> {
  const result: Record<number, BodyExobiology> = {}
  if (!system) return result
  for (const body of system.bodies) {
    const exobiology = bodyExobiology(system, body, excludedSpecies)
    if (exobiology) result[body.bodyId] = exobiology
  }
  return result
}
