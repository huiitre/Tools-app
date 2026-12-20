const fs = require('fs')
const os = require('os')
const path = require('path')
const { execFile } = require('child_process')
const logger = require('../logger/LoggerService.cjs')

const SVC = 'RaiseWindow'
const SCRIPT_NAME = 'tools-raise-window'

const isKdeWayland = () =>
  process.platform === 'linux'
  && process.env.XDG_SESSION_TYPE === 'wayland'
  && (process.env.XDG_CURRENT_DESKTOP ?? '').toUpperCase().includes('KDE')

function qdbus(args) {
  return new Promise((resolve, reject) => {
    execFile('qdbus6', args, (error, stdout) => (error ? reject(error) : resolve(stdout.trim())))
  })
}

// Sous Wayland une fenêtre ne peut pas se mettre devant d'elle-même : un script KWin la monte, sans l'activer.
async function raiseWithKWin(pid) {
  const script = path.join(os.tmpdir(), `${SCRIPT_NAME}-${pid}.js`)
  fs.writeFileSync(script, `for (const w of workspace.windowList()) {
  if (w.normalWindow && w.pid === ${pid}) { if (w.minimized) w.minimized = false; workspace.raiseWindow(w) }
}`)
  // Un script resté chargé (échec précédent) empêcherait de le recharger sous le même nom.
  await qdbus(['org.kde.KWin', '/Scripting', 'org.kde.kwin.Scripting.unloadScript', SCRIPT_NAME]).catch(() => {})
  const id = await qdbus(['org.kde.KWin', '/Scripting', 'org.kde.kwin.Scripting.loadScript', script, SCRIPT_NAME])
  await qdbus(['org.kde.KWin', `/Scripting/Script${id}`, 'org.kde.kwin.Script.run'])
  await qdbus(['org.kde.KWin', '/Scripting', 'org.kde.kwin.Scripting.unloadScript', SCRIPT_NAME])
}

// Affiche la fenêtre devant les autres sans prendre le focus (le jeu garde le clavier).
async function raiseWindowWithoutFocus(win) {
  if (!win || win.isDestroyed()) return
  if (isKdeWayland()) {
    try {
      await raiseWithKWin(process.pid)
      return
    } catch (error) {
      logger.warn(SVC, `KWin n'a pas pu monter la fenêtre : ${error.message}`)
    }
  }
  if (win.isMinimized()) win.restore()
  win.showInactive()
  win.moveTop()
}

module.exports = { raiseWindowWithoutFocus, raiseWithKWin }
