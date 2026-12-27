import { describe, expect, it } from 'vitest'
import type { EngineeringFleet, FleetModule, FleetShip, WishlistLine } from '../types/engineering.types'
import type { BuildModule, BuildSheet, BuildSlot, FittedModule, ShipBuild } from '../types/outfitting.types'
import { slotLabel } from './engineeringLabels'
import { comparedSlots, lineShipLabel, moduleFamilies, sameModules, shipSlotRows, sourceShipOf, withSlot } from './shipBuild'
import { formatDuration } from './shipStatistics'

const fitted = (name: string, nameFr: string | null, size: number, rating: string): FittedModule => ({
  key: `${name}${size}${rating}`, item: '', name, nameFr, class: size, rating, mount: null, preEngineered: false, target: null,
  price: 0, mass: 0, power: 0, engineering: null,
})
const cargo: BuildModule = { slot: 'Slot01_Size8', module: 'cargo', engineering: null }
const drive: BuildModule = { slot: 'FrameShiftDrive', module: 'fsd', engineering: null }

describe('équipement d\'un projet', () => {
  it('remplace ou vide un seul emplacement', () => {
    expect(withSlot([cargo, drive], 'Slot01_Size8', 'shield', null)).toEqual([drive, { ...cargo, module: 'shield' }])
    expect(withSlot([cargo, drive], 'Slot01_Size8', null, null)).toEqual([drive])
  })

  it('compare sans tenir compte de l\'ordre', () => {
    expect(sameModules([cargo, drive], [drive, cargo])).toBe(true)
    expect(sameModules([cargo], [drive])).toBe(false)
  })
})

describe('emplacements d\'un vaisseau possédé', () => {
  const rack = { slot: 'Slot05_Size5', category: 'internal' } as FleetModule
  const slots: BuildSlot[] = ['Slot05_Size5', 'Slot06_Size5'].map(slot => ({ slot, category: 'internal', size: 5, module: null }))

  it('montre aussi ceux qui sont vides', () => {
    expect(shipSlotRows([rack], slots, 'internal')).toEqual([{ slot: 'Slot05_Size5', module: rack }, { slot: 'Slot06_Size5', module: null }])
    expect(shipSlotRows([rack], slots, 'hardpoint')).toEqual([])
  })

  it('garde les modules du journal quand les emplacements sont inconnus', () => {
    expect(shipSlotRows([rack], [], 'internal')).toEqual([{ slot: 'Slot05_Size5', module: rack }])
  })
})

describe('emplacements comparés', () => {
  const sheet = (grade: number | null) => ({
    slots: [
      { slot: 'Radar', category: 'standard', size: 4, module: { key: 'radar', engineering: grade && { blueprint: 'Light Weight', grade, experimental: null, modifiers: null } } },
      { slot: 'Slot01_Size5', category: 'internal', size: 5, module: null },
    ],
  }) as unknown as BuildSheet

  it('voit un module amélioré autrement', () => {
    expect(comparedSlots([sheet(3), sheet(3)], 'standard')[0].same).toBe(true)
    expect(comparedSlots([sheet(3), sheet(5)], 'standard')[0].same).toBe(false)
    expect(comparedSlots([sheet(null), sheet(5)], 'standard')[0].same).toBe(false)
    expect(comparedSlots([sheet(null), sheet(5)], 'internal')).toMatchObject([{ slot: 'Slot01_Size5', same: true, modules: [null, null] }])
  })
})

describe('vaisseau copié par un projet', () => {
  // Le premier vaisseau d'un commandant porte le numéro 0.
  const ship = { shipId: 0, type: 'Explorer_NX', modules: [] as FleetModule[] } as FleetShip
  const build = { ship: 'explorer_nx', sourceShipId: 0 } as ShipBuild

  it('le retrouve par son numéro et son modèle', () => {
    expect(sourceShipOf(build, [ship])).toBe(ship)
    expect(sourceShipOf({ ...build, sourceShipId: null }, [ship])).toBeNull()
    expect(sourceShipOf({ ...build, ship: 'mandalay' }, [ship])).toBeNull()
    expect(sourceShipOf(build, [])).toBeNull()
  })
})

describe('choix d\'un module', () => {
  const modules = [fitted('Cargo Rack', 'Compartiment soute', 1, 'E'), fitted('Cargo Rack', 'Compartiment soute', 8, 'E'), fitted('Fuel Tank', null, 3, 'C')]

  it('regroupe par nom, les plus grands d\'abord', () => {
    const families = moduleFamilies(modules, '')
    expect(families.map(family => family.name)).toEqual(['Compartiment soute', 'Fuel Tank'])
    expect(families[0].modules.map(module => module.class)).toEqual([8, 1])
  })

  it('cherche en français et en anglais', () => {
    expect(moduleFamilies(modules, 'soute')).toHaveLength(1)
    expect(moduleFamilies(modules, 'cargo')).toHaveLength(1)
    expect(moduleFamilies(modules, 'laser')).toHaveLength(0)
  })
})

describe('libellés', () => {
  it('nomme le projet d\'une ligne de wishlist', () => {
    const line = { buildId: 7, shipId: null } as WishlistLine
    expect(lineShipLabel(line, { ships: [] } as unknown as EngineeringFleet, [{ id: 7, name: 'Minage' } as ShipBuild])).toBe('Projet Minage')
    expect(lineShipLabel({ ...line, buildId: null }, { ships: [] } as unknown as EngineeringFleet, [])).toBe('Hors vaisseau')
  })

  it('lit les emplacements réservés et les durées', () => {
    expect(slotLabel('Military01')).toBe('Militaire 1')
    expect(slotLabel('Cargo02')).toBe('Soute 2')
    expect(formatDuration(119.9)).toBe('1 min 59')
    expect(formatDuration(59.6)).toBe('60 s')
  })
})
