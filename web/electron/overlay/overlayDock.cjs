// Calculs du collage d'un overlay contre un autre (rectangles en pixels d'écran), sans fenêtre.

const SIDES = ['top', 'bottom', 'left', 'right']
const OPPOSITE = { top: 'bottom', bottom: 'top', left: 'right', right: 'left' }
const SNAP_DISTANCE = 30
const MIN_ROOM_HEIGHT = 120
const START_GAP = SNAP_DISTANCE + 10
// Largeur supposée d'un overlay pas encore affiché.
const START_WIDTH = 640

const right = (rect) => rect.x + rect.width
const bottom = (rect) => rect.y + rect.height

function hasRoom(target, side, width, screenArea) {
  if (side === 'top') return target.y - screenArea.y >= MIN_ROOM_HEIGHT
  if (side === 'bottom') return bottom(screenArea) - bottom(target) >= MIN_ROOM_HEIGHT
  if (side === 'left') return target.x - screenArea.x >= width
  return right(screenArea) - right(target) >= width
}

// Côté réellement utilisé : le côté choisi, sinon l'opposé puis un autre s'il ne tient pas à l'écran.
function usableSide(target, side, width, screenArea) {
  const candidates = [side, OPPOSITE[side], ...SIDES]
  return candidates.find((candidate) => hasRoom(target, candidate, width, screenArea)) ?? side
}

// Au-dessus et en dessous : largeur de la cible. Partout : pas plus haut que la place à l'écran.
function dockLayout(target, side, screenArea) {
  if (side === 'top') return { width: target.width, maxHeight: target.y - screenArea.y }
  if (side === 'bottom') return { width: target.width, maxHeight: bottom(screenArea) - bottom(target) }
  return { width: null, maxHeight: bottom(screenArea) - target.y }
}

function dockPosition(target, side, size) {
  if (side === 'top') return { x: target.x, y: target.y - size.height }
  if (side === 'bottom') return { x: target.x, y: bottom(target) }
  if (side === 'left') return { x: target.x - size.width, y: target.y }
  return { x: right(target), y: target.y }
}

// Côté de la cible dont le rectangle déplacé est assez proche, null s'il est libre.
function sideNear(target, rect, screenArea) {
  const besideX = rect.x < right(target) && right(rect) > target.x
  const besideY = rect.y < bottom(target) && bottom(rect) > target.y
  const gaps = [
    { side: 'top', beside: besideX, gap: Math.abs(bottom(rect) - target.y) },
    { side: 'bottom', beside: besideX, gap: Math.abs(rect.y - bottom(target)) },
    { side: 'left', beside: besideY, gap: Math.abs(right(rect) - target.x) },
    { side: 'right', beside: besideY, gap: Math.abs(rect.x - right(target)) },
  ].filter(({ side, beside, gap }) => beside && gap <= SNAP_DISTANCE && hasRoom(target, side, rect.width, screenArea))
  gaps.sort((a, b) => a.gap - b.gap)
  return gaps[0]?.side ?? null
}

// Première position d'un overlay libre : à côté de la cible, trop loin pour s'y coller ; null s'il n'y a pas la place.
function startBeside(target, screenArea) {
  const needed = START_WIDTH + START_GAP
  if (hasRoom(target, 'right', needed, screenArea)) return { x: right(target) + START_GAP, y: target.y }
  if (hasRoom(target, 'left', needed, screenArea)) return { x: target.x - needed, y: target.y }
  return null
}

module.exports = { SIDES, startBeside, usableSide, dockLayout, dockPosition, sideNear }
