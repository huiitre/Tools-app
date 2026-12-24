import { expect, it } from 'vitest'
import { balanceSeries } from './balanceChart'

it('trace le solde après chaque prélèvement, jusqu’à épuisement', () => {
  const [balance, threshold] = balanceSeries({
    weeklyUpkeep: 10, estimatedBalance: 35, weeksCovered: 3, coveredDuration: null, thresholdWeeks: 2, thresholdDuration: null, belowThreshold: false,
    nextChargeAt: '2026-12-24T07:00:00Z', thresholdReachedAt: null, emptyAt: null,
  }, Date.parse('2026-12-23T12:00:00Z'))
  expect(balance.points.map(point => point.value)).toEqual([35, 25, 15, 5])
  expect(new Date(balance.points[3].time).toISOString()).toBe('2027-01-07T07:00:00.000Z')
  expect(threshold.points.map(point => point.value)).toEqual([20, 20])
})
