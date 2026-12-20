import { describe, expect, it } from 'vitest'
import { emptySystem, isFirstDiscovery, recordOrganic, recordScan, recordSignals, shortBodyName } from './currentSystem'
import type { BodyDetails, OrganicSample, ScannedBody } from '@/modules/EliteDangerous/system/types/system.types'

const details: BodyDetails = {
  parents: [], luminosity: null, atmosphereType: null, atmosphere: null, atmosphereComposition: [], gravity: null,
  temperatureK: null, pressure: null, volcanism: null, materials: [], orbitalPeriodS: null, wasFootfalled: false, massEm: null, stellarMass: null,
}
const scan = (bodyId: number, name: string, distanceLs: number): ScannedBody =>
  ({ bodyId, name, kind: 'planet', type: 'Icy body', distanceLs, landable: true, terraformable: false, wasDiscovered: false, wasMapped: false, details })

const stratum = { symbol: '$Codex_Ent_Stratum_Genus_Name;', label: 'Stratum' }
const bacterium = { symbol: '$Codex_Ent_Bacterial_Genus_Name;', label: 'Bacterium' }

describe('système courant', () => {
  it('raccourcit le nom des astres', () => {
    expect(shortBodyName('Eafots QV-Y b55-3', 'Eafots QV-Y b55-3 B 3 a')).toBe('B 3 a')
    expect(shortBodyName('Sol', 'Earth')).toBe('Earth')
  })

  it('est une première découverte dès qu\'un astre scanné n\'avait jamais été découvert', () => {
    const system = recordScan(emptySystem(1, 'S'), { ...scan(1, 'S 1', 10), wasDiscovered: true })
    expect(isFirstDiscovery(system)).toBe(false)
    expect(isFirstDiscovery(recordScan(system, scan(2, 'S 2', 20)))).toBe(true)
  })

  it('range les astres par distance, les non scannés à la fin', () => {
    let system = emptySystem(1, 'S')
    system = recordSignals(system, { bodyId: 9, name: 'S 9', biological: 2, geological: 0, genera: [] })
    system = recordScan(system, scan(5, 'S 5', 900))
    system = recordScan(system, scan(3, 'S 3', 12))
    expect(system.bodies.map(b => b.shortName)).toEqual(['3', '5', '9'])
  })

  it('complète un astre connu par ses signaux, sans perdre les genres du scan de surface', () => {
    let system = emptySystem(1, 'S')
    system = recordSignals(system, { bodyId: 5, name: 'S 5', biological: 2, geological: 0, genera: [] })
    system = recordSignals(system, { bodyId: 5, name: 'S 5', biological: 2, geological: 0, genera: [stratum, bacterium] })
    system = recordSignals(system, { bodyId: 5, name: 'S 5', biological: 2, geological: 1, genera: [] })
    system = recordScan(system, scan(5, 'S 5', 40))
    expect(system.bodies[0]).toMatchObject({ type: 'Icy body', biologicalSignals: 2, geologicalSignals: 1, genera: [stratum, bacterium], shortName: '5' })
  })

  it('compte les échantillons : Log, Sample, Sample, Analyse', () => {
    let system = recordScan(emptySystem(1, 'S'), scan(5, 'S 5', 40))
    const sample = (scanType: OrganicSample['scanType']): OrganicSample =>
      ({ bodyId: 5, scanType, species: '$Codex_Ent_Stratum_07_Name;', speciesLabel: 'Stratum Tectonicas', variantLabel: 'Stratum Tectonicas - Vert', wasLogged: false })
    system = recordOrganic(system, sample('Log'))
    system = recordOrganic(system, sample('Sample'))
    expect(system.bodies[0].organics).toMatchObject([{ samples: 2, variantLabel: 'Stratum Tectonicas - Vert' }])
    system = recordOrganic(system, sample('Sample'))
    system = recordOrganic(system, sample('Analyse'))
    system = recordOrganic(system, sample('Log'))
    expect(system.bodies[0].organics).toMatchObject([{ samples: 3 }])
  })
})
