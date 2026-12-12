const fs = require('fs')
const path = require('path')
const { app } = require('electron')
const logger = require('../logger/LoggerService.cjs')

const SVC = 'OverlayPrefs'

// Position de chaque overlay, retrouvée à sa prochaine ouverture (fichier, comme les préférences du switcher).
class OverlayPrefs {
  constructor() {
    this.positions = null
  }

  _file() {
    return path.join(app.getPath('userData'), 'overlay-prefs.json')
  }

  _load() {
    if (this.positions) return this.positions
    try {
      this.positions = JSON.parse(fs.readFileSync(this._file(), 'utf8')).positions ?? {}
    } catch {
      this.positions = {}
    }
    return this.positions
  }

  getPosition(id) {
    return this._load()[id] ?? null
  }

  setPosition(id, position) {
    this._load()[id] = position
    try {
      fs.writeFileSync(this._file(), JSON.stringify({ positions: this.positions }, null, 2))
    } catch (e) {
      logger.warn(SVC, `Écriture impossible : ${e.message}`)
    }
  }
}

module.exports = { OverlayPrefs }
