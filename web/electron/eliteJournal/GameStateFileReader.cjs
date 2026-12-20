const fs = require('fs')
const path = require('path')
const { EventEmitter } = require('events')

// Status.json porte la position à la surface : relu souvent pour ne rien ajouter au rythme du jeu (1 à 3 s à pied).
const POLL_INTERVAL_MS = 100

// Lit les fichiers d'état que le jeu réécrit en entier à côté du journal (Status.json, NavRoute.json, Cargo.json…).
// Transmet chaque fichier modifié tel quel, sans filtre ni interprétation.
//
// 'file' : { name, content }
//   name    : nom du fichier, ex. « Status.json »
//   content : son contenu JSON, déjà lu
class GameStateFileReader extends EventEmitter {
  constructor(folder) {
    super()
    this.folder = folder
    // nom du fichier → date de modification déjà transmise
    this.seen = new Map()
    this.timer = null
    this.stopped = false
  }

  start() {
    this.poll()
    this.timer = setInterval(() => this.poll(), POLL_INTERVAL_MS)
  }

  stop() {
    this.stopped = true
    clearInterval(this.timer)
  }

  poll() {
    if (this.stopped) return
    let names
    try {
      names = fs.readdirSync(this.folder).filter(name => name.endsWith('.json'))
    } catch {
      return
    }
    for (const name of names) this._readIfChanged(name)
  }

  _readIfChanged(name) {
    try {
      const file = path.join(this.folder, name)
      const modifiedAt = fs.statSync(file).mtimeMs
      if (this.seen.get(name) === modifiedAt) return
      const text = fs.readFileSync(file, 'utf8')
      // Le jeu peut être en train de l'écrire, ou l'a vidé : relu au prochain relevé.
      if (text.trim() === '') return
      const content = JSON.parse(text)
      this.seen.set(name, modifiedAt)
      this.emit('file', { name, content })
    } catch {
      // Fichier en cours d'écriture ou supprimé : relu au prochain relevé.
    }
  }
}

module.exports = { GameStateFileReader }
