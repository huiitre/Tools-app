import { describe, expect, it } from 'vitest'
import { describeNextJump, isScoopable } from './nextJump'
import type { PlottedRoute } from '@/modules/EliteDangerous/navigation/types/plottedRoute.types'

const route: PlottedRoute = {
  steps: [
    { id64: 1, name: 'Départ', starClass: 'K', x: 0, y: 0, z: 0 },
    { id64: 2, name: 'B', starClass: 'M', x: 3, y: 4, z: 0 },
    { id64: 3, name: 'C', starClass: 'DA', x: 3, y: 4, z: 10 },
    { id64: 4, name: 'Arrivée', starClass: 'G', x: 3, y: 4, z: 30 },
  ],
}

describe('étoile écopable', () => {
  it('reconnaît KGBFOAM, géantes comprises, et refuse naines blanches, étoiles à neutrons et naines brunes', () => {
    expect(['K', 'G', 'B', 'F', 'O', 'A', 'M', 'M_RedGiant', 'K_OrangeGiant'].every(isScoopable)).toBe(true)
    expect(['DA', 'N', 'H', 'L', 'T', 'Y', 'TTS', 'C', 'W'].some(isScoopable)).toBe(false)
  })
})

describe('prochain saut', () => {
  it('compte les sauts restants et la destination depuis la route tracée', () => {
    const next = describeNextJump({ id64: 2, name: 'B', starClass: 'M', remainingJumps: null }, route)
    expect(next).toMatchObject({ name: 'B', starClass: 'M', scoopable: true, remainingJumps: 3, isLastJump: false, destination: 'Arrivée', destinationStarClass: 'G' })
  })

  it('mesure la distance restante en suivant la route et donne les étapes suivantes sans la destination', () => {
    const next = describeNextJump({ id64: 2, name: 'B', starClass: 'M', remainingJumps: null }, route)
    expect(next.jumpLy).toBe(5)
    expect(next.remainingLy).toBe(35)
    expect(next.upcoming.map(step => step.name)).toEqual(['C'])
  })

  it('garde toute la suite de la route, cible et destination comprises', () => {
    const next = describeNextJump({ id64: 2, name: 'B', starClass: 'M', remainingJumps: null }, route)
    expect(next.ahead.map(step => step.name)).toEqual(['B', 'C', 'Arrivée'])
  })

  it('signale le dernier saut', () => {
    const next = describeNextJump({ id64: 4, name: 'Arrivée', starClass: 'G', remainingJumps: 1 }, route)
    expect(next.isLastJump).toBe(true)
  })

  it("se contente du journal pour une cible hors de la route tracée", () => {
    const next = describeNextJump({ id64: 9, name: 'Ailleurs', starClass: 'N', remainingJumps: 2 }, route)
    expect(next).toMatchObject({ scoopable: false, remainingJumps: 2, isLastJump: false, destination: null, jumpLy: null, remainingLy: null, upcoming: [], ahead: [] })
  })
})
