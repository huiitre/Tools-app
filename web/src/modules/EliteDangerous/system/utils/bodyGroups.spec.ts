import { describe, expect, it } from 'vitest'
import { groupBodies } from './bodyGroups'
import type { SystemBody } from '@/modules/EliteDangerous/system/types/system.types'

const body = (shortName: string, kind: 'star' | 'planet' = 'planet'): SystemBody => ({
  bodyId: 0, name: shortName, shortName, kind, type: null, distanceLs: 0, landable: false, terraformable: false,
  wasDiscovered: true, wasMapped: true, biologicalSignals: 0, geologicalSignals: 0, genera: [], details: null, organics: [], knownFrom: null,
})

describe('astres groupés par étoile', () => {
  it('range planètes et lunes sous leur étoile, et les orbites communes à part', () => {
    const groups = groupBodies([body('A', 'star'), body('A 1'), body('A 2 a'), body('B', 'star'), body('AB 1 e a')])
    expect(groups.map(g => [g.key, g.star?.shortName ?? null, g.bodies.map(b => `${b.body.shortName}:${b.depth}`)])).toEqual([
      ['A', 'A', ['A 1:0', 'A 2 a:1']],
      ['B', 'B', []],
      ['AB', null, ['AB 1 e a:2']],
    ])
  })

  it("range tout sous l'étoile unique d'un système", () => {
    const groups = groupBodies([body('', 'star'), body('1'), body('1 a')])
    expect(groups).toHaveLength(1)
    expect(groups[0].bodies.map(b => b.depth)).toEqual([0, 1])
  })

  it("range sous l'étoile principale une étoile unique qui porte le nom du système", () => {
    const groups = groupBodies([body('Eafots CW-E d11-8', 'star'), body('1'), body('5 a')])
    expect(groups).toHaveLength(1)
    expect(groups[0].key).toBe('')
    expect(groups[0].star?.shortName).toBe('Eafots CW-E d11-8')
    expect(groups[0].bodies.map(item => item.body.shortName)).toEqual(['1', '5 a'])
  })

  it('place chaque lune sous sa planète, quelle que soit la distance', () => {
    const groups = groupBodies([body('AB 1 f'), body('AB 10'), body('AB 1'), body('AB 2'), body('AB 1 a')])
    expect(groups[0].bodies.map(b => b.body.shortName)).toEqual(['AB 1', 'AB 1 a', 'AB 1 f', 'AB 2', 'AB 10'])
  })
})
