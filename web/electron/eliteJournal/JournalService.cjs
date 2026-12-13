const logger = require('../logger/LoggerService.cjs')
const { JournalReader } = require('./JournalReader.cjs')
const { detectJournalFolder, isFolder } = require('./journalFolder.cjs')

const SVC = 'EliteJournal'

// Choisit le dossier (réglage de l'utilisateur, sinon détection), lance la lecture et tient son état à jour.
class JournalService {
  constructor(prefs, home, { onBatch, onStatus }) {
    this.prefs = prefs
    this.home = home
    this.onBatch = onBatch
    this.onStatus = onStatus
    this.reader = null
    this.status = { state: 'stopped', folder: null, customFolder: prefs.getFolder(), file: null }
  }

  getStatus() {
    return this.status
  }

  // Toujours relancé depuis le début de la session : une fenêtre rechargée retrouve tout l'état.
  async start() {
    this._stopReader()
    const customFolder = this.prefs.getFolder()
    const folder = customFolder ?? detectJournalFolder(process.platform, this.home)

    if (!folder || !isFolder(folder)) {
      logger.warn(SVC, `Dossier du journal introuvable${folder ? ` : ${folder}` : ''}`)
      this._setStatus({ state: 'folder-missing', folder, customFolder, file: null })
      return this.status
    }

    logger.info(SVC, `Lecture du journal : ${folder}`)
    this._setStatus({ state: 'waiting', folder, customFolder, file: null })

    const reader = new JournalReader(folder)
    this.reader = reader
    reader.on('file', (file) => this._setStatus({ state: 'reading', folder, customFolder, file }))
    reader.on('batch', (batch) => {
      if (batch.sessionStart) logger.info(SVC, `Session ouverte : ${batch.events.length} événements`)
      this.onBatch(batch)
    })
    await reader.start()
    return this.status
  }

  stop() {
    this._stopReader()
    this._setStatus({ ...this.status, state: 'stopped', file: null })
  }

  // null = revenir à la détection automatique.
  async setFolder(folder) {
    if (folder !== null && !isFolder(folder)) return { success: false, error: 'Ce dossier est introuvable.' }
    if (!this.prefs.setFolder(folder)) return { success: false, error: "Le réglage n'a pas pu être enregistré." }
    await this.start()
    return { success: true }
  }

  _stopReader() {
    this.reader?.stop()
    this.reader = null
  }

  _setStatus(status) {
    this.status = status
    this.onStatus(status)
  }
}

module.exports = { JournalService }
