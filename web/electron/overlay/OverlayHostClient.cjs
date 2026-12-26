const { app } = require('electron')
const { spawn } = require('child_process')
const path = require('path')
const readline = require('readline')
const logger = require('../logger/LoggerService.cjs')
const { HOST_MESSAGE_PREFIX } = require('./overlayProtocol.cjs')

const SVC = 'Overlay'
const STDERR_TAIL_LINES = 20

// Côté application : lance l'hôte des overlays à la première ouverture et lui transmet les ordres.
class OverlayHostClient {
  constructor(prefs, listener) {
    this.prefs = prefs
    this.listener = listener
    this.host = null
    this.ready = false
    this.pending = []
    this.openIds = new Set()
    this.stderrTail = []
  }

  open(options) {
    const { id, ...state } = options
    const position = this.prefs.getPosition(id)
    const size = this.prefs.getSize(id)
    const locked = this.prefs.isLocked(id)
    const dock = this.prefs.getDock(id)
    this.openIds.add(id)
    this._send({ type: 'open', id, state, position, size, locked, dock })
  }

  update(id, state) {
    if (this.openIds.has(id)) this._send({ type: 'update', id, state })
  }

  close(id) {
    if (this.openIds.has(id)) this._send({ type: 'close', id })
  }

  closeAll() {
    for (const id of this.openIds) this.close(id)
  }

  // Sous Wayland, seul l'hôte (X11) peut écrire sans focus : il est lancé au besoin, même sans overlay ouvert.
  // Faux ailleurs : l'appelant écrit lui-même.
  writeClipboard(text) {
    if (process.platform !== 'linux' || !process.env.WAYLAND_DISPLAY) return false
    this._send({ type: 'clipboard', text })
    return true
  }

  stop() {
    if (this.host) this.host.kill()
  }

  _send(message) {
    this._ensureHost()
    if (this.ready) this.host.stdin.write(`${JSON.stringify(message)}\n`)
    else this.pending.push(message)
  }

  _ensureHost() {
    if (this.host) return
    this.host = spawn(process.execPath, this._hostArgs(), { env: this._hostEnv(), stdio: ['pipe', 'pipe', 'pipe'] })
    logger.info(SVC, `Hôte des overlays lancé (pid ${this.host.pid})`)

    readline.createInterface({ input: this.host.stdout }).on('line', (line) => this._onHostLine(line))
    // Chromium écrit beaucoup sur stderr : seules les dernières lignes servent, à un arrêt anormal.
    this.stderrTail = []
    readline.createInterface({ input: this.host.stderr }).on('line', (line) => {
      this.stderrTail.push(line)
      if (this.stderrTail.length > STDERR_TAIL_LINES) this.stderrTail.shift()
    })
    this.host.on('exit', (code) => this._onHostExit(code))
  }

  _hostArgs() {
    const args = []
    // En développement l'exécutable est Electron lui-même : il lui faut le script principal.
    if (!app.isPackaged) args.push(path.join(__dirname, '..', 'main.cjs'))
    args.push('--overlay-host')
    // Sous Linux l'option X11 n'a d'effet que sur la ligne de commande, pas via appendSwitch.
    if (process.platform === 'linux') args.push('--ozone-platform=x11')
    if (process.argv.includes('--no-sandbox')) args.push('--no-sandbox')
    return args
  }

  _hostEnv() {
    const env = { ...process.env }
    delete env.ELECTRON_RUN_AS_NODE
    return env
  }

  _onHostLine(line) {
    if (!line.startsWith(HOST_MESSAGE_PREFIX)) return
    let message
    try {
      message = JSON.parse(line.slice(HOST_MESSAGE_PREFIX.length))
    } catch {
      return
    }

    if (message.type === 'ready') {
      this.ready = true
      for (const pending of this.pending) this.host.stdin.write(`${JSON.stringify(pending)}\n`)
      this.pending = []
    } else if (message.type === 'moved') {
      this.prefs.setPosition(message.id, message.position)
    } else if (message.type === 'sized') {
      this.prefs.setSize(message.id, message.size)
    } else if (message.type === 'locked') {
      this.prefs.setLocked(message.id, message.locked)
    } else if (message.type === 'docked') {
      this.prefs.setDock(message.id, message.side)
    } else if (message.type === 'event') {
      this.listener.onEvent({ id: message.id, name: message.name, payload: message.payload })
    } else if (message.type === 'show-tools') {
      this.listener.onShowTools?.()
    } else if (message.type === 'closed') {
      this.openIds.delete(message.id)
      this.listener.onClosed(message.id, message.byUser === true)
    }
  }

  _onHostExit(code) {
    if (code === 0 || code === null) logger.info(SVC, `Hôte des overlays arrêté (code ${code})`)
    else logger.error(SVC, `Hôte des overlays arrêté (code ${code}) : ${this.stderrTail.join(' | ')}`)
    for (const id of this.openIds) this.listener.onClosed(id, false)
    this.openIds.clear()
    this.host = null
    this.ready = false
    this.pending = []
  }
}

module.exports = { OverlayHostClient }
