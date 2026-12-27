const { app, BrowserWindow, clipboard, ipcMain, screen } = require('electron')
const path = require('path')
const readline = require('readline')
const { overlayWindowOptions } = require('./overlayWindowOptions.cjs')
const { HOST_MESSAGE_PREFIX } = require('./overlayProtocol.cjs')
const { dockLayout, dockPosition, sideNear, startBeside, usableSide } = require('./overlayDock.cjs')

// Hôte des overlays, process lancé avec `--overlay-host` : seul en X11 sous Linux, ordres sur stdin, réponses sur stdout.

const DRAG_TICK_MS = 16
const DEFAULT_OFFSET = 80
const RAISE_EVERY_MS = 2000
const MIN_WIDTH = 160
const MIN_HEIGHT = 80

// id de l'overlay → { win, state, position, drag, size, fitted, locked, dock, layout }
// size = choisie à la main (null = ajustée au contenu), fitted = dernière taille du contenu
// dock = côté où il se colle à state.dockTo (null = libre), layout = largeur et hauteur imposées par ce collage
const overlays = new Map()

function send(message) {
  if (process.stdout.destroyed) return
  process.stdout.write(`${HOST_MESSAGE_PREFIX}${JSON.stringify(message)}\n`)
}

function overlayOf(sender) {
  for (const [id, overlay] of overlays) {
    if (!overlay.win.isDestroyed() && overlay.win.webContents === sender) return { id, overlay }
  }
  return null
}

function contentUrl(id) {
  const hash = `/overlay/${encodeURIComponent(id)}`
  if (process.env.ELECTRON_DEV === 'true') return { url: `http://localhost:5173/#${hash}` }
  return { file: path.join(__dirname, '..', '..', 'dist', 'index.html'), hash }
}

// Position retenue si elle tombe sur un écran branché, sinon un coin de l'écran principal.
function resolvePosition(position) {
  if (position) {
    const visible = screen.getAllDisplays().some(({ bounds }) =>
      position.x >= bounds.x && position.x < bounds.x + bounds.width
      && position.y >= bounds.y && position.y < bounds.y + bounds.height)
    if (visible) return position
  }
  const { workArea } = screen.getPrimaryDisplay()
  return { x: workArea.x + DEFAULT_OFFSET, y: workArea.y + DEFAULT_OFFSET }
}

// Gardée dès la première ouverture : au lancement suivant, la cible n'a pas encore sa taille.
function firstFreePosition(id, state) {
  const target = state?.startsFree ? dockTarget({ state }) : null
  if (!target) return null
  const bounds = boundsOf(target)
  const position = startBeside(bounds, screen.getDisplayMatching(bounds).bounds)
  if (position) send({ type: 'moved', id, position })
  return position
}

function open({ id, state, position, size, locked, dock }) {
  const existing = overlays.get(id)
  if (existing && !existing.win.isDestroyed()) {
    update({ id, state })
    return
  }

  const preload = path.join(__dirname, '..', 'preloads', 'overlay.cjs')
  const start = resolvePosition(position ?? firstFreePosition(id, state))
  const win = new BrowserWindow(overlayWindowOptions(process.platform, preload, start))
  win.setAlwaysOnTop(true, 'screen-saver')
  // Taille retenue ignorée si l'overlay n'est pas (ou plus) redimensionnable.
  const kept = state?.resizable === true ? size ?? null : null
  if (kept) win.setContentSize(kept.width, kept.height)
  // Tant que l'utilisateur n'a rien choisi : collé en haut, ou libre si l'overlay le demande.
  const side = !state?.dockTo || dock === 'free' ? null : dock ?? (state.startsFree ? null : 'top')
  overlays.set(id, { win, state, position: start, drag: null, size: kept, fitted: null, locked: locked === true, dock: side, layout: null })
  placeDocked(id)

  const target = contentUrl(id)
  if (target.url) win.loadURL(target.url)
  else win.loadFile(target.file, { hash: target.hash })

  win.once('ready-to-show', () => win.showInactive())
  win.on('closed', () => {
    const overlay = overlays.get(id)
    if (overlay) clearInterval(overlay.drag)
    overlays.delete(id)
    placeDocked(id)
    send({ type: 'closed', id, byUser: overlay?.closedByUser === true })
  })
}

function update({ id, state }) {
  const overlay = overlays.get(id)
  if (!overlay || overlay.win.isDestroyed()) return
  overlay.state = state
  overlay.win.webContents.send('overlay:state', state)
}

// Sous Linux, une fenêtre Wayland sans focus ne peut pas écrire le presse-papiers ; un client X11 le peut.
function writeClipboard({ text }) {
  clipboard.writeText(String(text))
}

function close({ id }) {
  const overlay = overlays.get(id)
  // destroy : fermeture immédiate, un overlay rouvert aussitôt ne réutilise pas une fenêtre en train de se fermer.
  if (overlay && !overlay.win.isDestroyed()) overlay.win.destroy()
}

// Taille demandée, jamais celle relue sur la fenêtre : relue, elle gagne un pixel par appel sur un écran à l'échelle 1,5.
function requestedSize(overlay) {
  if (overlay.size) return overlay.size
  if (overlay.fitted) return overlay.fitted
  const [width, height] = overlay.win.getContentSize()
  return { width, height }
}

// Position demandée, pas celle relue : même raison que la taille.
function boundsOf(overlay) {
  return { ...overlay.position, ...requestedSize(overlay) }
}

function moveTo(overlay, position) {
  overlay.position = position
  // Pas de setPosition : il agrandit la fenêtre à chaque appel sur un écran mis à l'échelle, jusqu'à saturer la mémoire.
  overlay.win.setBounds(boundsOf(overlay))
}

function dockTarget(overlay) {
  const target = overlays.get(overlay.state?.dockTo)
  return target && !target.win.isDestroyed() ? target : null
}

function setLayout(overlay, layout) {
  if (overlay.layout?.width === layout?.width && overlay.layout?.maxHeight === layout?.maxHeight) return
  overlay.layout = layout
  overlay.win.webContents.send('overlay:layout', layout)
}

// Colle l'overlay à sa cible ; libre ou cible fermée : il reste où il est, à la taille de son contenu.
function place(overlay) {
  if (overlay.win.isDestroyed()) return
  const target = overlay.dock ? dockTarget(overlay) : null
  if (!target) {
    setLayout(overlay, null)
    return
  }
  const bounds = boundsOf(target)
  const { bounds: area } = screen.getDisplayMatching(bounds)
  const size = requestedSize(overlay)
  const side = usableSide(bounds, overlay.dock, size.width, area)
  setLayout(overlay, dockLayout(bounds, side, area))
  moveTo(overlay, dockPosition(bounds, side, size))
}

// L'overlay a bougé ou changé de taille : lui s'il est collé, puis ceux qui sont collés à lui.
function placeDocked(id) {
  for (const [otherId, other] of overlays) {
    if (!other.drag && (otherId === id || other.state?.dockTo === id)) place(other)
  }
}

// Une fenêtre notification ne se déplace pas à la souris (KWin l'ignore) : on suit le curseur.
function startDrag(id, overlay) {
  if (overlay.locked) return
  clearInterval(overlay.drag)
  const cursor = screen.getCursorScreenPoint()
  const grab = { dx: cursor.x - overlay.position.x, dy: cursor.y - overlay.position.y }
  let last = cursor
  overlay.drag = setInterval(() => {
    if (overlay.win.isDestroyed()) return
    const point = screen.getCursorScreenPoint()
    if (point.x === last.x && point.y === last.y) return
    last = point
    moveTo(overlay, { x: point.x - grab.dx, y: point.y - grab.dy })
    snap(overlay)
    placeDocked(id)
  }, DRAG_TICK_MS)
}

// Pendant le déplacement : collé au bord approché, sinon libre. La largeur ne change qu'au lâcher, sous le curseur.
function snap(overlay) {
  const target = dockTarget(overlay)
  if (!target) return
  const bounds = boundsOf(target)
  const { bounds: area } = screen.getDisplayMatching(bounds)
  overlay.dock = sideNear(bounds, boundsOf(overlay), area)
  if (overlay.dock) moveTo(overlay, dockPosition(bounds, overlay.dock, requestedSize(overlay)))
}

function stopDrag(id, overlay) {
  if (!overlay.drag) return
  clearInterval(overlay.drag)
  overlay.drag = null
  placeDocked(id)
  send({ type: 'moved', id, position: overlay.position })
  if (overlay.state?.dockTo) send({ type: 'docked', id, side: overlay.dock ?? 'free' })
}

// Coin bas-droit : même principe que le déplacement, la taille suit le curseur.
function startResize(id, overlay) {
  if (overlay.locked || overlay.state?.resizable !== true) return
  clearInterval(overlay.drag)
  const cursor = screen.getCursorScreenPoint()
  const [width, height] = overlay.win.getContentSize()
  overlay.size = { width, height }
  overlay.drag = setInterval(() => {
    if (overlay.win.isDestroyed()) return
    const point = screen.getCursorScreenPoint()
    overlay.size = {
      width: Math.max(MIN_WIDTH, width + point.x - cursor.x),
      height: Math.max(MIN_HEIGHT, height + point.y - cursor.y),
    }
    overlay.win.setContentSize(overlay.size.width, overlay.size.height)
  }, DRAG_TICK_MS)
}

function stopResize(id, overlay) {
  if (!overlay.drag) return
  clearInterval(overlay.drag)
  overlay.drag = null
  send({ type: 'sized', id, size: overlay.size })
}

function resetSize(id, overlay) {
  if (overlay.locked) return
  overlay.size = null
  send({ type: 'sized', id, size: null })
}

function registerWindowIpc() {
  ipcMain.handle('overlay:get-state', (event) => overlayOf(event.sender)?.overlay.state ?? null)

  ipcMain.handle('overlay:get-layout', (event) => overlayOf(event.sender)?.overlay.layout ?? null)
  ipcMain.handle('overlay:get-locked', (event) => overlayOf(event.sender)?.overlay.locked ?? false)
  ipcMain.on('overlay:set-locked', (event, locked) => {
    const found = overlayOf(event.sender)
    if (!found) return
    found.overlay.locked = locked === true
    send({ type: 'locked', id: found.id, locked: found.overlay.locked })
  })

  // Ajustement au contenu, ignoré quand l'utilisateur a choisi la taille.
  ipcMain.on('overlay:resize', (event, size) => {
    const found = overlayOf(event.sender)
    if (!found || found.overlay.size) return
    found.overlay.fitted = { width: Math.ceil(size.width), height: Math.ceil(size.height) }
    found.overlay.win.setContentSize(found.overlay.fitted.width, found.overlay.fitted.height)
    placeDocked(found.id)
  })
  ipcMain.handle('overlay:is-sized', (event) => !!overlayOf(event.sender)?.overlay.size)
  ipcMain.on('overlay:resize-start', (event) => {
    const found = overlayOf(event.sender)
    if (found) startResize(found.id, found.overlay)
  })
  ipcMain.on('overlay:resize-stop', (event) => {
    const found = overlayOf(event.sender)
    if (found) stopResize(found.id, found.overlay)
  })
  ipcMain.on('overlay:reset-size', (event) => {
    const found = overlayOf(event.sender)
    if (found) resetSize(found.id, found.overlay)
  })
  ipcMain.on('overlay:drag-start', (event) => {
    const found = overlayOf(event.sender)
    if (found) startDrag(found.id, found.overlay)
  })
  ipcMain.on('overlay:drag-stop', (event) => {
    const found = overlayOf(event.sender)
    if (found) stopDrag(found.id, found.overlay)
  })
  ipcMain.on('overlay:emit', (event, name, payload) => {
    const found = overlayOf(event.sender)
    if (found) send({ type: 'event', id: found.id, name, payload })
  })
  ipcMain.on('overlay:copy', (_, text) => writeClipboard({ text }))
  // La fenêtre Tools appartient à l'application : l'hôte transmet seulement la demande.
  ipcMain.on('overlay:show-tools', () => send({ type: 'show-tools' }))
  ipcMain.on('overlay:close', (event) => {
    const found = overlayOf(event.sender)
    if (!found) return
    found.overlay.closedByUser = true
    found.overlay.win.close()
  })
}

function listenToApplication() {
  const commands = { open, update, close, clipboard: writeClipboard }
  const input = readline.createInterface({ input: process.stdin })
  input.on('line', (line) => {
    try {
      const message = JSON.parse(line)
      commands[message.type]?.(message)
    } catch {
      // Ligne illisible : ignorée, l'application ne parle qu'en JSON.
    }
  })
  // L'application est partie (fermée ou plantée) : l'hôte n'a plus de raison d'exister.
  input.on('close', () => app.exit(0))
}

function start() {
  // Tube fermé (EPIPE) : l'application est partie pendant que l'hôte lui écrivait, l'hôte s'arrête aussi.
  for (const stream of [process.stdout, process.stderr]) {
    stream.on('error', (err) => {
      if (err.code !== 'EPIPE') throw err
      app.exit(0)
    })
  }

  // Profil séparé : deux process Chromium ne partagent pas un même dossier de profil.
  app.setPath('userData', path.join(app.getPath('userData'), 'overlay-host'))

  // L'hôte vit tant que l'application vit, même sans aucun overlay ouvert.
  app.on('window-all-closed', () => {})

  app.whenReady().then(() => {
    registerWindowIpc()
    listenToApplication()
    // Un autre programme peut passer au-dessus : on remonte les overlays, sauf pendant un déplacement.
    setInterval(() => {
      for (const overlay of overlays.values()) {
        if (!overlay.drag && !overlay.win.isDestroyed()) overlay.win.moveTop()
      }
    }, RAISE_EVERY_MS)
    send({ type: 'ready' })
  })
}

module.exports = { start }
