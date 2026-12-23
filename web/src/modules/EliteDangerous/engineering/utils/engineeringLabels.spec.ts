import { describe, expect, it } from 'vitest'
import { slotLabel } from './engineeringLabels'

describe('libellés de la page Ingénierie', () => {
  it('traduit les emplacements du journal', () => {
    expect(slotLabel('Slot03_Size5')).toBe('Optionnel 3 (taille 5)')
    expect(slotLabel('LargeHardpoint2')).toBe('Arme grande 2')
    expect(slotLabel('TinyHardpoint4')).toBe('Utilitaire 4')
    expect(slotLabel('FrameShiftDrive')).toBe('Réacteur FSD')
    expect(slotLabel('PlanetaryApproachSuite')).toBe('PlanetaryApproachSuite')
  })
})
