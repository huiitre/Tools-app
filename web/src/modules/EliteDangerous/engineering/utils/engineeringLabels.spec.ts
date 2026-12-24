import { describe, expect, it } from 'vitest'
import { lineEngineerLabel, slotLabel } from './engineeringLabels'

describe('libellés de la page Ingénierie', () => {
  it('traduit les emplacements du journal', () => {
    expect(slotLabel('Slot03_Size5')).toBe('Optionnel 3 (taille 5)')
    expect(slotLabel('LargeHardpoint2')).toBe('Arme grande 2')
    expect(slotLabel('TinyHardpoint4')).toBe('Utilitaire 4')
    expect(slotLabel('FrameShiftDrive')).toBe('Réacteur FSD')
    expect(slotLabel('PlanetaryApproachSuite')).toBe('PlanetaryApproachSuite')
  })

  it('dit ce qui manque à un ingénieur pour une ligne', () => {
    expect(lineEngineerLabel({ name: 'Farseer', progress: 'Unlocked', rank: 5, ready: true }, 5)).toBe('Farseer')
    expect(lineEngineerLabel({ name: 'Martuuk', progress: 'Unlocked', rank: 4, ready: false }, 5)).toBe('Martuuk · rang 4 sur 5')
    expect(lineEngineerLabel({ name: 'Dekker', progress: 'Invited', rank: null, ready: false }, 5)).toBe('Dekker · invité')
    expect(lineEngineerLabel({ name: 'Hicks', progress: null, rank: null, ready: false }, 5)).toBe('Hicks · inconnu')
  })
})
