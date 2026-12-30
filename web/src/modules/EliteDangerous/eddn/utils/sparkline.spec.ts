import { describe, expect, it } from 'vitest'
import { sparklinePoints } from './sparkline'

describe('sparklinePoints', () => {
  it('place le plus haut relevé en haut et le dernier à droite', () => {
    expect(sparklinePoints([0, 50, 100], 60, 16)).toBe('0.0,16.0 30.0,8.0 60.0,0.0')
  })

  it('reste à plat en bas quand rien n\'arrive', () => {
    expect(sparklinePoints([0, 0], 60, 16)).toBe('0.0,16.0 60.0,16.0')
  })

  it('n\'a pas de courbe avec un seul relevé', () => {
    expect(sparklinePoints([5], 60, 16)).toBe('')
  })
})
