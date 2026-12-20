// Vue d'une carte zoomable : décalage en pixels de l'écran, puis échelle.
export interface MapView {
  x: number
  y: number
  scale: number
}

export const MIN_SCALE = 1
// Assez pour voir la bulle (150 al, 3 px de la carte).
export const MAX_SCALE = 40

// Zoom autour d'un point de l'écran : ce point reste sous le curseur.
export function zoomAt(view: MapView, nextScale: number, originX: number, originY: number): MapView {
  const scale = Math.min(MAX_SCALE, Math.max(MIN_SCALE, nextScale))
  const ratio = scale / view.scale
  return { x: originX - (originX - view.x) * ratio, y: originY - (originY - view.y) * ratio, scale }
}

// Vue centrée sur un point de la carte (fraction de sa largeur et de sa hauteur), pour un cadre carré de `frameSize` px.
export function centerOn(left: number, top: number, scale: number, frameSize: number): MapView {
  const size = frameSize * scale
  return { x: frameSize / 2 - left * size, y: frameSize / 2 - top * size, scale }
}

// Point de la carte au centre du cadre (fraction de sa largeur et de sa hauteur).
export function centerOf(view: MapView, frameSize: number): { left: number; top: number } {
  const size = frameSize * view.scale
  return { left: (frameSize / 2 - view.x) / size, top: (frameSize / 2 - view.y) / size }
}

// viewBox du SVG de la carte (côté `mapSize` en unités SVG) qui montre la vue ; les traits gardent leur épaisseur.
export function toViewBox(view: MapView, frameSize: number, mapSize: number): string {
  const unitsPerPixel = mapSize / (frameSize * view.scale)
  return `${-view.x * unitsPerPixel} ${-view.y * unitsPerPixel} ${mapSize / view.scale} ${mapSize / view.scale}`
}
