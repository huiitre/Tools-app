import { describe, expect, it } from 'vitest'
import type { ItineraryBody, ItinerarySystem } from '../types/itinerary.types'
import { footerStats, statGroups, systemValue } from './itineraryStats'

const step = (name: string, extra: Partial<ItinerarySystem>): ItinerarySystem => ({ id64: 1, name, jumps: 1, bodies: [], ...extra })
const body = (id64: number, extra: Partial<ItineraryBody> = {}): ItineraryBody => ({
  id64, name: `P${id64}`, subtype: 'Water world', distance_to_arrival: 10, estimated_scan_value: 100, estimated_mapping_value: 1_000, ...extra,
})
const valueOf = (groups: ReturnType<typeof statGroups>, label: string) => groups.flat().find(stat => stat.label === label)?.value

describe('statistiques des itinéraires', () => {
  it('planètes : la valeur restante enlève les étapes faites et les planètes cochées', () => {
    const systems = [step('A', { bodies: [body(1)] }), step('B', { jumps: 2, bodies: [body(2), body(3)] }), step('C', { bodies: [body(4)] })]
    const groups = statGroups('exploration', systems, 1, [2], { range: '60' })
    expect(valueOf(groups, 'Val. map totale')).toBe('4 kCr')
    expect(valueOf(groups, 'Val. restante')).toBe('2 kCr')
    expect(valueOf(groups, 'Sauts restants')).toBe(3)
    expect(valueOf(groups, 'Water Worlds')).toBe(4)
    expect(valueOf(groups, 'Portée')).toBe('60 al')
  })

  it('planètes : les espèces connues remplacent la valeur de cartographie', () => {
    const landmarks = [{ count: 3, subtype: 'Stratum Tectonicas', type: 'Stratum', value: 19_000_000 }]
    const systems = [step('A', { bodies: [body(1, { landmarks })] })]
    expect(systemValue(systems[0], true)).toBe(19_000_000)
    expect(valueOf(statGroups('exobiology', systems, 0, [], {}), 'Stratum')).toBe(3)
    expect(footerStats('exobiology', systems, 0, [])[1]).toEqual({ label: 'Val. bio', value: '19.00 MCr' })
  })

  it("trajet : l'étape en cours est déjà rejointe", () => {
    const hop = (name: string, jumps: number, distance: number, neutron: boolean) => step(name, { jumps, distance, travel: { neutron, refuel: false } })
    const systems = [hop('A', 0, 0, false), hop('B', 1, 80, true), hop('C', 1, 500, false)]
    const groups = statGroups('travel', systems, 1, [], {})
    expect(valueOf(groups, 'Distance totale')).toBe('580 al')
    expect(valueOf(groups, 'Distance restante')).toBe('500 al')
    expect(valueOf(groups, 'Sauts restants')).toBe(1)
    expect(valueOf(groups, 'Étoiles à neutrons')).toBe(1)
    expect(valueOf(groups, 'Pleins à faire')).toBeUndefined()
    expect(valueOf(groups, 'Corps')).toBeUndefined()
  })

  it('commerce : une boucle sans quantité donne un profit par tonne', () => {
    const trade = (amount: number, profit: number) => ({
      station: 'S', distance_to_arrival: 1, prices_updated_at: 0, buy: [], profit, sell: [{ name: 'Or', amount, price: 10 }],
    })
    const route = (amount: number) => [step('A', { jumps: 0, trade: trade(amount, 0) }), step('B', { jumps: 0, trade: trade(amount, 5_000) })]
    expect(valueOf(statGroups('trade', route(200), 0, [], {}), 'Profit total')).toBe('5 kCr')
    expect(valueOf(statGroups('trade', route(0), 1, [], {}), 'Profit par tonne')).toBe('5 kCr')
    expect(valueOf(statGroups('trade', route(0), 1, [], {}), 'Profit restant')).toBe('—')
  })

  it("ingénieurs : l'étape en cours compte dans ce qui reste", () => {
    const engineer = { name: 'Farseer', works: [{ module: 'FSD', name: 'Portée', grade: 5 }] }
    const systems = [step('A', { jumps: 0 }), step('B', { jumps: 0, engineer }), step('C', { jumps: 0, engineer })]
    expect(valueOf(statGroups('engineers', systems, 1, [], {}), 'Restantes')).toBe(2)
    expect(valueOf(statGroups('engineers', systems, 2, [], {}), 'Restantes')).toBe(1)
  })
})
