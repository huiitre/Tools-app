const fs = require('fs')
const path = require('path')
const { EventEmitter } = require('events')
const logger = require('../logger/LoggerService.cjs')
const { listJournalFiles, sessionOf } = require('./journalFolder.cjs')

const SVC = 'EliteJournal'
const POLL_INTERVAL_MS = 1000
const LINE_FEED = 0x0a

// Lit le journal d'un dossier : la dernière session en entier, puis chaque nouvelle ligne.
// Transmet tous les événements tels quels, sans filtre ni interprétation.
//
// 'batch' : { sessionStart, live, events }
//   sessionStart : ces événements ouvrent une session, ce qui précède est périmé
//   live         : false pour la relecture du démarrage, true pour ce qui arrive ensuite
class JournalReader extends EventEmitter {
  constructor(folder) {
    super()
    this.folder = folder
    this.file = null
    this.offset = 0
    this.pending = Buffer.alloc(0)
    this.live = false
    this.polling = false
    this.stopped = false
    this.timer = null
  }

  async start() {
    await this.poll()
    if (this.stopped) return
    // Relevé régulier : la surveillance de fichiers est peu fiable sur un fichier que le jeu garde ouvert.
    this.timer = setInterval(() => this.poll(), POLL_INTERVAL_MS)
  }

  stop() {
    this.stopped = true
    clearInterval(this.timer)
  }

  async poll() {
    if (this.polling || this.stopped) return
    this.polling = true
    try {
      await this._readCurrentFile()
      for (const file of this._nextFiles()) await this._openFile(file)
      this.live = true
    } catch (e) {
      logger.warn(SVC, `Lecture impossible : ${e.message}`)
    } finally {
      this.polling = false
    }
  }

  // Au démarrage : les fichiers de la dernière session. Ensuite : ceux créés après le fichier en cours.
  _nextFiles() {
    const files = listJournalFiles(this.folder)
    if (files.length === 0) return []
    if (this.file) return files.filter(file => file > this.file)
    const lastSession = sessionOf(files.at(-1))
    return files.filter(file => sessionOf(file) === lastSession)
  }

  async _openFile(file) {
    const sessionStart = this.file === null || sessionOf(file) !== sessionOf(this.file)
    const events = await this._readEvents(file, 0, Buffer.alloc(0))
    if (this.stopped) return
    this.file = file
    this.emit('file', file)
    this.emit('batch', { sessionStart, live: this.live, events })
  }

  async _readCurrentFile() {
    if (!this.file) return
    const events = await this._readEvents(this.file, this.offset, this.pending)
    if (this.stopped || events.length === 0) return
    this.emit('batch', { sessionStart: false, live: this.live, events })
  }

  async _readEvents(file, offset, pending) {
    const handle = await fs.promises.open(path.join(this.folder, file), 'r')
    try {
      const { size } = await handle.stat()
      const added = Buffer.alloc(Math.max(0, size - offset))
      const { bytesRead } = await handle.read(added, 0, added.length, offset)
      const content = Buffer.concat([pending, added.subarray(0, bytesRead)])

      // Le jeu peut être en train d'écrire : une ligne sans fin attend le prochain relevé.
      const end = content.lastIndexOf(LINE_FEED) + 1
      this.offset = offset + bytesRead
      this.pending = content.subarray(end)
      return this._parseLines(content.subarray(0, end).toString('utf8'))
    } finally {
      await handle.close()
    }
  }

  _parseLines(text) {
    const events = []
    for (const line of text.split('\n')) {
      if (line.trim() === '') continue
      try {
        events.push(JSON.parse(line))
      } catch {
        logger.warn(SVC, `Ligne illisible ignorée : ${line.slice(0, 120)}`)
      }
    }
    return events
  }
}

module.exports = { JournalReader }
