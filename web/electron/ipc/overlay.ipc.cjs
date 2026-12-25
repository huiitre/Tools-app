const { ipcMain } = require('electron')
const { raiseWindowWithoutFocus } = require('../desktop/raiseWindow.cjs')
const { OverlayHostClient } = require('../overlay/OverlayHostClient.cjs')
const { OverlayPrefs } = require('../overlay/OverlayPrefs.cjs')

let client = null

// Les modules ouvrent, alimentent et ferment leurs overlays ; clics et fermetures reviennent à la fenêtre principale.
function registerOverlayIpc(getMainWindow) {
  const toMainWindow = (channel, payload) => {
    const win = getMainWindow()
    if (win && !win.isDestroyed()) win.webContents.send(channel, payload)
  }

  client = new OverlayHostClient(new OverlayPrefs(), {
    onEvent: (event) => toMainWindow('overlay:event', event),
    onClosed: (id, byUser) => toMainWindow('overlay:closed', { id, byUser }),
    // Icône de Tools d'un overlay : la fenêtre passe devant, le jeu garde le focus.
    onShowTools: () => raiseWindowWithoutFocus(getMainWindow()),
  })

  ipcMain.handle('overlay:open', (_, options) => client.open(options))
  ipcMain.handle('overlay:update', (_, id, state) => client.update(id, state))
  ipcMain.handle('overlay:close', (_, id) => client.close(id))
}

// Pendant une partie Tools n'a pas le focus : l'hôte des overlays écrit le presse-papiers à sa place.
function writeClipboardThroughHost(text) {
  return client?.writeClipboard(text) ?? false
}

// La page a été rechargée : elle ne connaît plus ses overlays et rouvre elle-même ceux qui étaient affichés.
function closeAllOverlays() {
  client?.closeAll()
}

function stopOverlayHost() {
  client?.stop()
}

module.exports = { registerOverlayIpc, closeAllOverlays, stopOverlayHost, writeClipboardThroughHost }
