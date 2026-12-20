const fs = require('fs')
const path = require('path')
const { EventEmitter } = require('events')
const logger = require('../logger/LoggerService.cjs')
const { listJournalFiles } = require('./journalFolder.cjs')

const SVC = 'EliteJournal'
const POLL_INTERVAL_MS = 1000
const LINE_FEED = 0x0a
// Lit le journal d'un dossier : tous les fichiers depuis le premier, en un seul lot relu, puis chaque nouvelle ligne.
// Transmet tous les événements tels quels, sans filtre ni interprétation. Tout l'historique est relu pour que chaque
// domaine retrouve ce qui dépasse une session (prélèvements non vendus…) ; mesuré le 20/12/2026 : 104 fichiers,
// 84 500 événements, 0,2 s de lecture.
//
// 'batch' : { sessionStart, live, events }
//   sessionStart : vrai pour le lot de l'historique, qui remplace tout ce qui précède
//   live         : false pour l'historique, true pour ce qui arrive ensuite (relance du jeu comprise)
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
      if (this.file) {
        await this._readCurrentFile()
        for (const file of listJournalFiles(this.folder).filter(name => name > this.file)) await this._openFile(file)
      } else {
        await this._readHistory()
      }
      this.live = true
    } catch (e) {
      logger.warn(SVC, `Lecture impossible : ${e.message}`)
    } finally {
      this.polling = false
    }
  }

  // Au démarrage : tous les fichiers, du plus ancien au fichier en cours, dont la lecture continue ensuite.
  async _readHistory() {
    const files = listJournalFiles(this.folder)
    if (files.length === 0) return
    const current = files.at(-1)
    let events = []
    for (const file of files.slice(0, -1)) events = events.concat(await this._readWholeFile(file))
    events = events.concat(await this._readEvents(current, 0, Buffer.alloc(0)))
    if (this.stopped) return
    this.file = current
    this.emit('file', current)
    this.emit('batch', { sessionStart: true, live: false, events })
  }

  // Nouveau fichier (suite de session ou jeu relancé) : la suite du même flux.
  async _openFile(file) {
    const events = await this._readEvents(file, 0, Buffer.alloc(0))
    if (this.stopped) return
    this.file = file
    this.emit('file', file)
    this.emit('batch', { sessionStart: false, live: this.live, events })
  }

  // Lecture complète d'un fichier déjà terminé, sans toucher à la position de lecture en cours.
  async _readWholeFile(file) {
    try {
      const text = await fs.promises.readFile(path.join(this.folder, file), 'utf8')
      return this._parseLines(text)
    } catch (e) {
      logger.warn(SVC, `Lecture impossible de ${file} : ${e.message}`)
      return []
    }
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
