import type { CurrentSystem, SystemBody } from '@/modules/EliteDangerous/system/types/system.types'
import type { BodyExobiology, BodyFacts, ExobioLine, SystemStar } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'
import { expectedValue, firstLoggedBonusLikely, payout, predict, resolveParentStars } from './bioPredict'
import { findSpecies, JOURNAL_ATM_PA, JOURNAL_G_MS2 } from './exobioKnowledge'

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
    // shortcut: région inconnue (pas de carte des régions), règles régionales en probabilité neutre ; ajouter la carte de klightspeed si les prédictions dérivent.
    region: null,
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
      if (excludedSpecies.includes(prediction.species)) continue
      lines.push({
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
    signals: body.biologicalSignals,
  }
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
