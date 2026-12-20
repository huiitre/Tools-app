import { describe, expect, it } from 'vitest'
import { expectedValue, firstLoggedBonusLikely, inclusionProbabilities, predict, resolveParentStars } from './bioPredict'
import { bodyExobiology } from './bodyExobiology'
import { emptySystem, recordScan, recordSignals } from '@/modules/EliteDangerous/system/utils/currentSystem'
import { findGenus, findSpecies, JOURNAL_ATM_PA, JOURNAL_G_MS2, regionId } from './exobioKnowledge'
import type { BodyFacts, SystemStar } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'

// A 7 de Scheau Phoe IW-Z b47-3 (journal du 19/12/2026) : métallique, CO2 fin, 173 K, 0,21 g, 4 signaux biologiques.
const stars: SystemStar[] = [
  { bodyId: 2, parent: { kind: 'barycentre', id: 1 }, distanceLs: 0, facts: { starType: 'M', luminosity: 'Va' } },
  { bodyId: 3, parent: { kind: 'barycentre', id: 1 }, distanceLs: 1312.67, facts: { starType: 'L', luminosity: 'V' } },
  { bodyId: 4, parent: { kind: 'barycentre', id: 0 }, distanceLs: 253968.8, facts: { starType: 'L', luminosity: 'V' } },
]

function a7(): BodyFacts {
  return {
    planetClass: 'High metal content body',
    atmosphereType: 'CarbonDioxide',
    atmosphere: 'thin carbon dioxide atmosphere',
    atmosphereComposition: [{ name: 'CarbonDioxide', percent: 99.009911 }, { name: 'SulphurDioxide', percent: 0.990099 }],
    gravityG: 2.08767 / JOURNAL_G_MS2,
    temperatureK: 173.353104,
    pressureAtm: 6294.248535 / JOURNAL_ATM_PA,
    volcanism: '',
    landable: true,
    materials: [
      { name: 'iron', percent: 21.92 }, { name: 'nickel', percent: 16.58 }, { name: 'sulphur', percent: 15.49 },
      { name: 'carbon', percent: 13.03 }, { name: 'chromium', percent: 9.86 }, { name: 'phosphorus', percent: 8.34 },
      { name: 'zinc', percent: 5.96 }, { name: 'vanadium', percent: 5.38 }, { name: 'cadmium', percent: 1.7 },
      { name: 'mercury', percent: 0.96 }, { name: 'technetium', percent: 0.78 },
    ],
    parentStars: resolveParentStars([{ kind: 'star', id: 2 }, { kind: 'barycentre', id: 1 }, { kind: 'barycentre', id: 0 }], stars),
    distanceFromArrivalLs: 142.819949,
    systemName: 'Scheau Phoe IW-Z b47-3',
    starPos: [-5818.78125, -58.4375, -5160.65625],
    region: null,
    bioSignalCount: 4,
    systemStars: stars.map(star => star.facts),
    systemBodyClasses: ['High metal content body', 'Icy body', 'Rocky body', 'Rocky ice body', 'Sudarsky class I gas giant'],
    orbitalPeriodS: 10708836.317062,
    nearNebula: null,
  }
}

describe('prédiction des espèces', () => {
  it("donne les mêmes probabilités et couleurs que l'original sur A 7 de Scheau Phoe IW-Z b47-3", () => {
    // Sortie de l'original sur les mêmes données (probabilité arrondie à 4 décimales, couleur).
    const shown = predict(a7(), []).map(p => [p.species, Number(p.likelihood.toFixed(4)), p.variant])
    expect(shown).toEqual([
      ['Stratum Tectonicas', 0.97, 'Green'],
      ['Bacterium Aurasus', 0.924, 'Teal'],
      ['Concha Labiata', 0.6059, 'Orange'],
      ['Frutexa Metallicum', 0.508, 'Grey'],
      ['Tussock Serrati', 0.1898, 'Emerald'],
      ['Tussock Pennatis', 0.1898, 'Emerald'],
      ['Tussock Propagito', 0.1898, 'Emerald'],
      ['Frutexa Acus', 0.0765, 'Grey'],
      ['Frutexa Fera', 0.0765, 'Grey'],
      ['Concha Renibus', 0.055, null],
      ['Fungoida Gelata', 0.048, null],
      ['Bacterium Tela', 0.046, null],
      ['Aleoida Arcus', 0.0425, 'Emerald'],
      ['Recepta Deltahedronix', 0.022, null],
      ['Recepta Conditivus', 0.022, 'Aquamarine'],
      ['Recepta Umbrux', 0.022, 'Maroon'],
    ])
  })

  it('ne garde que les genres révélés par le DSS, chacun présent à coup sûr', () => {
    const predictions = predict(a7(), ['$Codex_Ent_Stratum_Genus_Name;', '$Codex_Ent_Bacterial_Genus_Name;'])
    expect(new Set(predictions.map(p => p.genus))).toEqual(new Set(['Stratum', 'Bacterium']))
    expect(predictions.every(p => p.confirmedGenus)).toBe(true)
    expect(predictions[0]).toMatchObject({ species: 'Stratum Tectonicas', likelihood: 1 })
  })

  it("ne prédit rien sur un astre non posable ou sans signal", () => {
    expect(predict({ ...a7(), landable: false }, [])).toEqual([])
    expect(predict({ ...a7(), bioSignalCount: 0 }, [])).toEqual([])
  })
})

describe('valeurs et bonus', () => {
  it('pondère la valeur par la probabilité, ×5 avec le bonus de première découverte', () => {
    const prediction = { genus: 'Stratum', species: 'Stratum Tectonicas', value: 19010800, colonyRangeM: 500, likelihood: 0.5, variant: null, confirmedGenus: false }
    expect(expectedValue(prediction, false)).toBe(9505400)
    expect(expectedValue(prediction, true)).toBe(47527000)
  })

  it("n'attend le bonus que sur un astre jamais foulé d'un système inhabité", () => {
    expect(firstLoggedBonusLikely(false, false, null)).toBe(true)
    expect(firstLoggedBonusLikely(true, false, null)).toBe(false)
    expect(firstLoggedBonusLikely(false, true, null)).toBe(false)
    expect(firstLoggedBonusLikely(false, false, true)).toBe(false)
  })

  it('répartit les présences sans dépasser le plafond', () => {
    expect(inclusionProbabilities([1, 1], 3, 0.97)).toEqual([0.97, 0.97])
    const p = inclusionProbabilities([4, 1, 1], 2, 0.97)
    expect(p[0]).toBeCloseTo(0.97)
    expect(p[1] + p[2]).toBeCloseTo(1.03)
  })
})

describe('base de connaissances', () => {
  it('retrouve genres, espèces et régions par nom ou par symbole du journal', () => {
    expect(findGenus('$Codex_Ent_Clepeus_Genus_Name;')?.name).toBe('Clypeus')
    expect(findGenus('stratum')?.name).toBe('Stratum')
    expect(findSpecies('Stratum Tectonicas - Lime')?.value).toBe(19010800)
    expect(regionId('$Codex_RegionName_18;')).toBe(18)
    expect(regionId("Ryker's Hope")).toBe(3)
  })
})

describe('espèces décochées', () => {
  const facts = a7()
  let system = emptySystem(1, facts.systemName, facts.starPos, false)
  system = recordScan(system, { bodyId: 2, name: `${facts.systemName} A`, kind: 'star', type: 'M', distanceLs: 0, landable: false, terraformable: false, wasDiscovered: true, wasMapped: true,
    details: { parents: [{ kind: 'barycentre', id: 1 }], luminosity: 'Va', atmosphereType: null, atmosphere: null, atmosphereComposition: [], gravity: null, temperatureK: null, pressure: null, volcanism: null, materials: [], orbitalPeriodS: null, wasFootfalled: null, massEm: null, stellarMass: null } })
  system = recordScan(system, { bodyId: 12, name: `${facts.systemName} A 7`, kind: 'planet', type: facts.planetClass, distanceLs: 142.8, landable: true, terraformable: false, wasDiscovered: true, wasMapped: true,
    details: { parents: [{ kind: 'star', id: 2 }], luminosity: null, atmosphereType: 'CarbonDioxide', atmosphere: facts.atmosphere, atmosphereComposition: facts.atmosphereComposition,
      gravity: 2.08767, temperatureK: 173.353104, pressure: 6294.248535, volcanism: '', materials: facts.materials, orbitalPeriodS: facts.orbitalPeriodS, wasFootfalled: true, massEm: null, stellarMass: null } })
  system = recordSignals(system, { bodyId: 12, name: `${facts.systemName} A 7`, biological: 4, geological: 0, genera: [] })
  const a7Body = system.bodies.find(item => item.bodyId === 12)!

  it('les retire des lignes', () => {
    const all = bodyExobiology(system, a7Body)!
    const without = bodyExobiology(system, a7Body, ['Stratum Tectonicas'])!
    expect(all.lines.map(item => item.species)).toContain('Stratum Tectonicas')
    expect(without.lines.map(item => item.species)).not.toContain('Stratum Tectonicas')
  })
})
