import { describe, expect, it } from 'vitest'
import { centerOf, centerOn, MAX_SCALE, toViewBox, zoomAt } from './mapView'

describe('zoom de la carte', () => {
  it('garde le point visé sous le curseur', () => {
    const view = zoomAt({ x: 0, y: 0, scale: 1 }, 2, 100, 50)
    expect(view).toEqual({ x: -100, y: -50, scale: 2 })
    // Le point de la carte sous le curseur avant le zoom y est encore après.
    expect((100 - view.x) / view.scale).toBe(100)
  })

  it('borne l\'échelle', () => {
    expect(zoomAt({ x: 0, y: 0, scale: 1 }, 0.2, 0, 0).scale).toBe(1)
    expect(zoomAt({ x: 0, y: 0, scale: 1 }, 99, 0, 0).scale).toBe(MAX_SCALE)
  })

  it('centre la vue sur un point', () => {
    const view = centerOn(0.25, 0.75, 4, 600)
    // Le point visé tombe au milieu du cadre.
    expect(view.x + 0.25 * 600 * 4).toBe(300)
    expect(view.y + 0.75 * 600 * 4).toBe(300)
  })

  it('retrouve le centre d\'une vue centrée', () => {
    expect(centerOf(centerOn(0.25, 0.75, 4, 600), 600)).toEqual({ left: 0.25, top: 0.75 })
  })

  it('donne le viewBox du SVG pour la vue', () => {
    expect(toViewBox({ x: 0, y: 0, scale: 1 }, 500, 2048)).toBe('0 0 2048 2048')
    expect(toViewBox({ x: -500, y: -250, scale: 2 }, 500, 2048)).toBe('1024 512 1024 1024')
  })
})
