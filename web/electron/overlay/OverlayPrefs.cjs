const fs = require('fs')
const path = require('path')
const { app } = require('electron')
const logger = require('../logger/LoggerService.cjs')

const SVC = 'OverlayPrefs'

// Position, taille choisie à la main, verrou et côté de collage de chaque overlay, retrouvés à sa prochaine ouverture (fichier, comme les préférences du switcher).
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
    this.prefs = { positions: saved.positions ?? {}, sizes: saved.sizes ?? {}, locked: saved.locked ?? {}, docks: saved.docks ?? {} }
    this._renameLegacyIds()
    return this.prefs
  }

  // shortcut: identifiants d'avant un renommage (Road to Riches → itinéraires, 19/12/2026), à retirer une fois Tools ouvert sur chaque poste.
  _renameLegacyIds() {
    const renamed = { 'elite-r2r': 'elite-itinerary' }
    for (const [oldId, newId] of Object.entries(renamed)) {
      for (const table of [this.prefs.positions, this.prefs.locked]) {
        if (oldId in table && !(newId in table)) table[newId] = table[oldId]
        delete table[oldId]
      }
    }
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

  // null : taille ajustée au contenu.
  getSize(id) {
    return this._load().sizes[id] ?? null
  }

  setSize(id, size) {
    if (size) this._load().sizes[id] = size
    else delete this._load().sizes[id]
    this._save()
  }

  // Côté de collage ('top', 'bottom', 'left', 'right'), 'free' si décollé, null si jamais choisi.
  getDock(id) {
    return this._load().docks[id] ?? null
  }

  setDock(id, side) {
    this._load().docks[id] = side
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
