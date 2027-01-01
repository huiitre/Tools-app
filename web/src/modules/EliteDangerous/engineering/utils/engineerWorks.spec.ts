import { describe, expect, it } from 'vitest'
import type { Blueprint, CraftRecipe, EngineerCard } from '../types/engineering.types'
import { engineerWorks, searchEngineers } from './engineerWorks'

function blueprint(target: string, name: string, engineersByGrade: string[][], experimental = false): Blueprint {
  const grades = engineersByGrade.map((engineers, index) => ({ grade: experimental ? null : index + 1, ingredients: [], engineers, effects: [] }))
  return { target, name, experimental, journalCodes: [], grades }
}

const blueprints = [
  blueprint('Sensors', 'Long Range', [['Hera'], ['Hera'], ['Lei']]),
  blueprint('Power Plant', 'Armoured', [['Hera'], ['Hera'], ['Hera']]),
  blueprint('Power Plant', 'Overcharged', [['Hera'], ['Lei'], ['Lei']]),
  blueprint('Power Plant', 'Monstered', [['Hera']], true),
  blueprint('Rail Gun', 'Long Range', [['Lei']]),
]
const crafts: CraftRecipe[] = [
  { kind: 'ON_FOOT_MODIFICATION', target: 'Suit', name: 'Night Vision', grade: null, ingredients: [], engineers: ['Oden'], effects: [] },
]

describe('améliorations proposées par un ingénieur', () => {
  it('donne le grade maximum de chaque plan et de chaque module, le plus haut en tête', () => {
    expect(engineerWorks('Hera', blueprints, crafts)).toEqual([
      { target: 'Power Plant', label: 'Générateur', topGrade: 3, plans: [{ name: 'Armoured', label: 'Armoured', topGrade: 3 }, { name: 'Overcharged', label: 'Overcharged', topGrade: 1 }], experimentals: [{ name: 'Monstered', label: 'Monstered', topGrade: null }] },
      { target: 'Sensors', label: 'Capteurs', topGrade: 2, plans: [{ name: 'Long Range', label: 'Long Range', topGrade: 2 }], experimentals: [] },
    ])
  })

  it('donne les modifications à pied sans grade, et rien pour un ingénieur absent des recettes', () => {
    expect(engineerWorks('Oden', blueprints, crafts)).toEqual([
      { target: 'Suit', label: 'Combinaison', topGrade: null, plans: [{ name: 'Night Vision', label: 'Night Vision', topGrade: null }], experimentals: [] },
    ])
    expect(engineerWorks('Yi Shen', blueprints, crafts)).toEqual([])
  })
})

describe('recherche d\'un ingénieur', () => {
  const entry = (name: string, step: string) => {
    const card: EngineerCard = {
      name, step, system: `Système ${name}`, base: null, permitRequired: false, odyssey: false, distance: 0, progress: null, rank: null,
      referrers: [], meeting: null, unlock: null, reputation: null, unlockItems: [],
    }
    return { card, works: engineerWorks(name, blueprints, crafts) }
  }
  const names = (search: string, entries = [entry('Hera', 'DISCOVER'), entry('Lei', 'DISCOVER'), entry('Oden', 'DONE')]) =>
    searchEngineers(entries, search).map(({ card }) => card.name)

  it('trouve par module en français ou en anglais, plan, effet expérimental, nom et lieu', () => {
    expect(names('generateur')).toEqual(['Hera', 'Lei'])
    expect(names('SENSORS')).toEqual(['Lei', 'Hera'])
    expect(names('monstered')).toEqual(['Hera'])
    expect(names('night')).toEqual(['Oden'])
    expect(names('système lei')).toEqual(['Lei'])
    expect(names('zzz')).toEqual([])
  })

  it('classe par état de déblocage, puis par grade du module cherché, puis par nom', () => {
    expect(names('capteurs', [entry('Lei', 'DISCOVER'), entry('Hera', 'DONE')])).toEqual(['Hera', 'Lei'])
    expect(names('capteurs', [entry('Hera', 'MEET'), entry('Lei', 'MEET')])).toEqual(['Lei', 'Hera'])
    expect(names('')).toEqual(['Oden', 'Hera', 'Lei'])
  })
})
