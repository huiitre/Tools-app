import { describe, expect, it } from 'vitest'
import { enterSystem, newLedger, recordAllBodiesFound, recordDeath, recordMapping, recordSale, recordScan, unsoldExploration } from './explorationLedger'
import { planetK, planetValue, starValue } from './cartographicValue'
import type { BodyScan } from '@/modules/EliteDangerous/exploration/types/exploration.types'

const scan = (systemAddress: number, bodyId: number, extra: Partial<BodyScan> = {}): BodyScan => ({
  systemAddress, systemName: `Sys ${systemAddress}`, bodyId, scanType: 'Detailed', starType: null, stellarMass: null,
  planetClass: 'Icy body', terraformState: null, massEm: 1, wasDiscovered: true, wasMapped: true, ...extra,
})
const icy = planetValue(planetK('Icy body', false), 1, { firstDiscoverer: false, mapped: false, firstMapped: false, efficient: true, odyssey: true })

describe('valeur cartographique', () => {
  it('suit la formule : étoile, planète, cartographie et première découverte', () => {
    expect(starValue('K', 1, false)).toBe(1218)
    expect(icy).toBe(500)
    const metal = (mapped: boolean, first: boolean) => planetValue(planetK('High metal content body', false), 1, { firstDiscoverer: first, mapped, firstMapped: first, efficient: true, odyssey: true })
    expect(metal(false, false)).toBe(15117)
    expect(metal(true, true)).toBeGreaterThan(metal(true, false))
  })
})

describe('découvertes non vendues', () => {
  it('compte tout un système, bonus de scan complet compris, jusqu\'à sa vente', () => {
    const ledger = newLedger()
    enterSystem(ledger, 1)
    recordScan(ledger, scan(1, 1))
    recordAllBodiesFound(ledger, 1, 'Sys 1', 1)
    expect(unsoldExploration(ledger)).toEqual({ systems: 1, total: icy + 1000 })
    recordSale(ledger, ['SYS 1'])
    expect(unsoldExploration(ledger)).toEqual({ systems: 0, total: 0 })
  })

  it('après une vente, ne compte que les astres nouveaux du système, et un système écarté de la vente n\'est plus compté', () => {
    const ledger = newLedger()
    recordScan(ledger, scan(1, 1))
    recordScan(ledger, scan(2, 1))
    enterSystem(ledger, 3)
    recordSale(ledger, ['Sys 1'])
    expect(unsoldExploration(ledger).systems).toBe(0)
    recordScan(ledger, scan(1, 1))
    expect(unsoldExploration(ledger).systems).toBe(0)
    recordScan(ledger, scan(1, 2))
    expect(unsoldExploration(ledger)).toEqual({ systems: 1, total: icy })
  })

  it('une cartographie vaut plus que le scan, et la mort perd tout', () => {
    const ledger = newLedger()
    recordScan(ledger, scan(1, 1))
    recordMapping(ledger, { systemAddress: 1, bodyId: 1, bodyName: 'Sys 1 1', probesUsed: 3, efficiencyTarget: 5 })
    expect(unsoldExploration(ledger).total).toBeGreaterThan(icy)
    recordDeath(ledger)
    expect(unsoldExploration(ledger)).toEqual({ systems: 0, total: 0 })
  })
})
