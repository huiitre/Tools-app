import { describe, expect, it } from 'vitest'
import type { Blueprint } from '../types/engineering.types'
import { lineEngineerLabel, lineLabel, slotLabel } from './engineeringLabels'

describe('libellés de la page Ingénierie', () => {
  it('traduit les emplacements du journal', () => {
    expect(slotLabel('Slot03_Size5')).toBe('Optionnel 3 (taille 5)')
    expect(slotLabel('LargeHardpoint2')).toBe('Arme grande 2')
    expect(slotLabel('TinyHardpoint4')).toBe('Utilitaire 4')
    expect(slotLabel('FrameShiftDrive')).toBe('FSD')
    expect(slotLabel('PlanetaryApproachSuite')).toBe('PlanetaryApproachSuite')
  })

  it("dit le plus grand module qu'un emplacement accepte", () => {
    expect(slotLabel('MainEngines', 6)).toBe('Propulseurs (taille 6)')
    expect(slotLabel('FighterBay01', 5)).toBe('Hangar 1 (taille 5)')
    expect(slotLabel('LimpetController01', 5)).toBe('Contrôleur de drones 1 (taille 5)')
    expect(slotLabel('Slot03_Size5', 5)).toBe('Optionnel 3 (taille 5)')
    expect(slotLabel('LargeHardpoint2', 3)).toBe('Arme grande 2')
    expect(slotLabel('TinyHardpoint4', 0)).toBe('Utilitaire 4')
    expect(slotLabel('Armour', 1)).toBe('Blindage')
  })

  it('met le module devant son amélioration', () => {
    const line = { id: 1, commanderFid: 'F1', shipId: null, buildId: 1, target: 'Armour', slot: 'Armour', blueprint: 'Heavy Duty', experimental: 'Deep Plating', rolls: [1], manualRolls: false, createdAt: '', module: null }
    const plan = (name: string, experimental: boolean, code: string): Blueprint => ({ target: 'Armour', name, experimental, journalCodes: [code], grades: [] })
    const blueprints = [plan('Heavy Duty', false, 'armour_heavyduty'), plan('Deep Plating', true, 'special_inconnu')]
    expect(lineLabel(line, blueprints)).toBe('Blindage : Blindage lourd')
    // Sans traduction, le nom anglais.
    expect(lineLabel({ ...line, blueprint: null }, blueprints)).toBe('Blindage : Deep Plating')
  })

  it('dit ce qui manque à un ingénieur pour une ligne', () => {
    expect(lineEngineerLabel({ name: 'Farseer', progress: 'Unlocked', rank: 5, ready: true }, 5)).toBe('Farseer')
    expect(lineEngineerLabel({ name: 'Martuuk', progress: 'Unlocked', rank: 4, ready: false }, 5)).toBe('Martuuk · rang 4 sur 5')
    expect(lineEngineerLabel({ name: 'Dekker', progress: 'Invited', rank: null, ready: false }, 5)).toBe('Dekker · invité')
    expect(lineEngineerLabel({ name: 'Hicks', progress: null, rank: null, ready: false }, 5)).toBe('Hicks · inconnu')
  })
})
