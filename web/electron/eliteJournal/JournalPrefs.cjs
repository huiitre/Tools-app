const fs = require('fs')
const path = require('path')
const { app } = require('electron')
const logger = require('../logger/LoggerService.cjs')

const SVC = 'EliteJournal'

// Dossier du journal choisi par l'utilisateur ; null = détection automatique.
class JournalPrefs {
  _file() {
    return path.join(app.getPath('userData'), 'elite-journal-prefs.json')
  }

  getFolder() {
    try {
      return JSON.parse(fs.readFileSync(this._file(), 'utf8')).folder ?? null
    } catch {
      // Pas encore de fichier : détection automatique.
      return null
    }
  }

  setFolder(folder) {
    try {
      fs.writeFileSync(this._file(), JSON.stringify({ folder }, null, 2))
      return true
    } catch (e) {
      logger.warn(SVC, `Écriture des préférences impossible : ${e.message}`)
      return false
    }
  }
}

module.exports = { JournalPrefs }
