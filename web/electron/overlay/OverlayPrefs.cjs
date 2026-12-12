const fs = require('fs')
const path = require('path')
const { app } = require('electron')
const logger = require('../logger/LoggerService.cjs')

const SVC = 'OverlayPrefs'

// Position et verrou de chaque overlay, retrouvés à sa prochaine ouverture (fichier, comme les préférences du switcher).
class OverlayPrefs {
  constructor() {
    this.prefs = null
  }

  _file() {
    return path.join(app.getPath('userData'), 'overlay-prefs.json')
  }

  _load() {
    if (this.prefs) return this.prefs
    let saved = {}
    try {
      saved = JSON.parse(fs.readFileSync(this._file(), 'utf8'))
    } catch {
      // Pas encore de fichier : préférences vides.
    }
    this.prefs = { positions: saved.positions ?? {}, locked: saved.locked ?? {} }
    return this.prefs
  }

  _save() {
    try {
      fs.writeFileSync(this._file(), JSON.stringify(this.prefs, null, 2))
    } catch (e) {
      logger.warn(SVC, `Écriture impossible : ${e.message}`)
    }
  }

  getPosition(id) {
    return this._load().positions[id] ?? null
  }

  setPosition(id, position) {
    this._load().positions[id] = position
    this._save()
  }

  isLocked(id) {
    return this._load().locked[id] === true
  }

  setLocked(id, locked) {
    this._load().locked[id] = locked
    this._save()
  }
}

module.exports = { OverlayPrefs }
