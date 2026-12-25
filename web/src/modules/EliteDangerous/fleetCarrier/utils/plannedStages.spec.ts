import { expect, it } from 'vitest'
import type { CarrierRouteStep } from '../types/fleetCarrier.types'
import { plannedStages } from './plannedStages'

const step = (systemName: string, distanceLy: number, isStop: boolean): CarrierRouteStep =>
  ({ systemAddress: 1, systemName, x: 0, y: 0, z: 0, distanceLy, mustRestock: false, restockTonnes: 0, hasIcyRing: false, isPristine: false, isStop })

it('découpe la route aux systèmes demandés', () => {
  expect(plannedStages([step('A', 0, true), step('b', 500, false), step('C', 200, true), step('D', 100, true)])).toEqual([
    { systemName: 'C', jumps: 2, distanceLy: 700 },
    { systemName: 'D', jumps: 1, distanceLy: 100 },
  ])
})
