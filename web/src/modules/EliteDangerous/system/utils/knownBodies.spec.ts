import { describe, expect, it } from 'vitest'
import type { KnownBody, KnownSystem, ScannedBody } from '@/modules/EliteDangerous/system/types/system.types'
import { emptySystem, recordScan, recordSignals } from './currentSystem'
import { footfallCandidates, recordFootfall, recordKnownBodies } from './knownBodies'

const SYSTEM = 'Eafots MH-K c22-7'

function known(bodyId: number, over: Partial<KnownBody> = {}): KnownBody {
  return {
    bodyId, name: `${SYSTEM} A ${bodyId}`, kind: 'planet', type: 'Rocky body', distanceLs: 100 * bodyId,
    landable: true, terraformable: false, parents: [], luminosity: null, atmosphere: 'Thin Carbon dioxide',
    atmosphereComposition: [], gravity: 1, temperatureK: 180, pressure: 500, volcanism: null, materials: [],
    orbitalPeriodS: null, massEm: 0.1, stellarMass: null, biologicalSignals: 2, geologicalSignals: 0,
    genera: ['$Codex_Ent_Stratum_Genus_Name;'], updatedAt: '2026-12-02T03:51:43Z', ...over,
  }
}

function source(bodies: KnownBody[]): KnownSystem {
  return { id64: 1, name: SYSTEM, source: 'spansh', bodies }
}

function scan(bodyId: number): ScannedBody {
  return {
    bodyId, name: `${SYSTEM} A ${bodyId}`, kind: 'planet', type: 'Icy body', distanceLs: 100 * bodyId, landable: true,
    terraformable: false, wasDiscovered: true, wasMapped: false,
    details: {
      parents: [], luminosity: null, atmosphereType: null, atmosphere: null, atmosphereComposition: [], gravity: 1,
      temperatureK: 100, pressure: 0, volcanism: null, materials: [], orbitalPeriodS: null, wasFootfalled: true,
      massEm: 0.1, stellarMass: null,
    },
  }
}

describe('recordKnownBodies', () => {
  it('ajoute les astres connus, marqués par leur source, triés par distance', () => {
    const system = recordKnownBodies(emptySystem(1, SYSTEM), source([known(3), known(1)]))

    expect(system.bodies.map(body => body.bodyId)).toEqual([1, 3])
    expect(system.bodies[0].knownFrom).toBe('spansh')
    expect(system.bodies[0].shortName).toBe('A 1')
    expect(system.bodies[0].genera).toEqual([{ symbol: '$Codex_Ent_Stratum_Genus_Name;', label: 'Stratum' }])
  })

  it('ne touche pas un astre déjà scanné, et le scan remplace un astre connu', () => {
    let system = recordScan(emptySystem(1, SYSTEM), scan(1))
    system = recordKnownBodies(system, source([known(1), known(2)]))
    expect(system.bodies[0].type).toBe('Icy body')
    expect(system.bodies[0].knownFrom).toBeNull()

    system = recordScan(system, scan(2))
    expect(system.bodies[1].knownFrom).toBeNull()
    expect(system.bodies[1].type).toBe('Icy body')
  })

  it('garde les signaux vus par le commandant', () => {
    let system = recordSignals(emptySystem(1, SYSTEM), { bodyId: 1, name: `${SYSTEM} A 1`, biological: 4, geological: 1, genera: [] })
    system = recordKnownBodies(system, source([known(1)]))

    expect(system.bodies[0].biologicalSignals).toBe(4)
    expect(system.bodies[0].knownFrom).toBe('spansh')
  })

  it('probablement pas foulé si la base n\'a rien reçu depuis Odyssey', () => {
    const system = recordKnownBodies(emptySystem(1, SYSTEM), source([known(1, { updatedAt: '2020-02-16T17:19:33Z' }), known(2)]))

    expect(system.bodies[0].details?.wasFootfalled).toBe(false)
    expect(system.bodies[1].details?.wasFootfalled).toBeNull()
  })
})

describe('foulé des astres connus', () => {
  it('demande les astres atterrissables et biologiques au foulé inconnu, puis applique la réponse', () => {
    let system = recordKnownBodies(emptySystem(1, SYSTEM), source([
      known(1), known(2, { landable: false }), known(3, { biologicalSignals: 0 }), known(4, { updatedAt: '2020-01-01T00:00:00Z' }), known(5),
    ]))
    expect(footfallCandidates(system)).toEqual([1, 5])

    system = recordFootfall(system, [{ bodyId: 1, wasFootfalled: true, seenAt: null }, { bodyId: 5, wasFootfalled: null, seenAt: null }])
    expect(system.bodies.find(body => body.bodyId === 1)?.details?.wasFootfalled).toBe(true)
    expect(system.bodies.find(body => body.bodyId === 5)?.details?.wasFootfalled).toBeNull()
  })
})
