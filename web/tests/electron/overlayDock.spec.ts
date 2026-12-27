import { describe, expect, it } from 'vitest'
import { dockLayout, dockPosition, sideNear, startBeside, usableSide } from '../../electron/overlay/overlayDock.cjs'

const screen = { x: 2560, y: 0, width: 2560, height: 1440 }
const main = { x: 3500, y: 305, width: 494, height: 400 }
const size = { width: 284, height: 200 }

describe("collage d'un overlay contre un autre", () => {
  it('se place bord à bord de chaque côté', () => {
    expect(dockPosition(main, 'top', size)).toEqual({ x: 3500, y: 105 })
    expect(dockPosition(main, 'bottom', size)).toEqual({ x: 3500, y: 705 })
    expect(dockPosition(main, 'left', size)).toEqual({ x: 3216, y: 305 })
    expect(dockPosition(main, 'right', size)).toEqual({ x: 3994, y: 305 })
  })

  it('prend la largeur de la cible en haut et en bas, et la place restante partout', () => {
    expect(dockLayout(main, 'top', screen)).toEqual({ width: 494, maxHeight: 305 })
    expect(dockLayout(main, 'bottom', screen)).toEqual({ width: 494, maxHeight: 735 })
    expect(dockLayout(main, 'left', screen)).toEqual({ width: null, maxHeight: 1135 })
  })

  it('colle au bord approché, pas au-delà de 30 pixels ni à côté de la cible', () => {
    expect(sideNear(main, { ...size, x: 3550, y: 85 }, screen)).toBe('top')
    expect(sideNear(main, { ...size, x: 3550, y: 725 }, screen)).toBe('bottom')
    expect(sideNear(main, { ...size, x: 3200, y: 350 }, screen)).toBe('left')
    expect(sideNear(main, { ...size, x: 4010, y: 350 }, screen)).toBe('right')
    expect(sideNear(main, { ...size, x: 3550, y: 60 }, screen)).toBeNull()
    expect(sideNear(main, { ...size, x: 2900, y: 105 }, screen)).toBeNull()
  })

  it("passe de l'autre côté quand l'écran ne laisse pas la place", () => {
    const atTop = { ...main, y: 10 }
    expect(usableSide(atTop, 'top', size.width, screen)).toBe('bottom')
    expect(sideNear(atTop, { ...size, x: 3550, y: -190 }, screen)).toBeNull()
    expect(usableSide({ ...main, x: 2600 }, 'left', size.width, screen)).toBe('right')
    expect(usableSide(main, 'top', size.width, screen)).toBe('top')
  })

  it("s'ouvre à côté de la cible sans s'y coller, à gauche si la droite manque de place", () => {
    const start = startBeside(main, screen)
    expect(start).toEqual({ x: 4034, y: 305 })
    expect(sideNear(main, { ...size, ...start }, screen)).toBeNull()
    expect(startBeside({ ...main, x: 4600 }, screen)).toEqual({ x: 3920, y: 305 })
    expect(startBeside({ ...main, x: 2600, width: 2480 }, screen)).toBeNull()
  })
})
