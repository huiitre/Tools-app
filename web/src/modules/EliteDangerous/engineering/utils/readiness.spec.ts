import { describe, expect, it } from 'vitest'
import type { MissingMaterial, Readiness, WishlistLine } from '../types/engineering.types'
import { READINESS, readinessView } from './readiness'

const material = (name: string, count: number): MissingMaterial => ({ symbol: name, name, nameFr: null, count })
const readiness = (change: Partial<Readiness>): Readiness =>
  ({ status: READINESS.lacking, needsTrades: false, reachableGrade: null, afterLineId: null, missing: [], ...change })

describe('readinessView', () => {
  it('dit si les échanges sont nécessaires', () => {
    expect(readinessView(readiness({ status: READINESS.ready }), [])).toMatchObject({ ready: true, needsTrades: false, text: 'Prêt' })
    expect(readinessView(readiness({ status: READINESS.ready, needsTrades: true }), [])).toMatchObject({ ready: true, needsTrades: true, text: 'Prêt après échanges' })
  })

  it('donne le grade faisable et ce qui manque', () => {
    expect(readinessView(readiness({ reachableGrade: 4, needsTrades: true, missing: [material('Fer', 5)] }), []))
      .toEqual({ ready: false, needsTrades: false, text: 'Faisable jusqu\'au grade 4 après échanges · manque 5 Fer', detail: null })
  })

  it('abrège une longue liste et la garde en détail', () => {
    const view = readinessView(readiness({ missing: ['A', 'B', 'C', 'D', 'E'].map(name => material(name, 1)) }), [])
    expect(view.text).toBe('Manque 1 A, 1 B, 1 C et 2 autres')
    expect(view.detail).toBe('1 A, 1 B, 1 C, 1 D, 1 E')
  })

  it('nomme le module à faire avant, ou l\'ingénieur à débloquer', () => {
    const lines = [{ id: 7, target: 'Armour' }] as WishlistLine[]
    expect(readinessView(readiness({ status: READINESS.afterLine, afterLineId: 7 }), lines).text).toBe('À faire après Blindage, qui monte l\'ingénieur')
    expect(readinessView(readiness({ status: READINESS.locked }), lines).text).toBe('Ingénieur à débloquer')
  })
})
