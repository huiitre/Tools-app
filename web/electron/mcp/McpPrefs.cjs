const crypto = require('crypto')
const fs = require('fs')
const path = require('path')
const { app } = require('electron')

// Réglages du serveur MCP. Fichier lisible par le seul compte de l'utilisateur : il contient le jeton d'accès.
class McpPrefs {
  _file() {
    return path.join(app.getPath('userData'), 'mcp-prefs.json')
  }

  read() {
    let saved = {}
    try {
      saved = JSON.parse(fs.readFileSync(this._file(), 'utf8'))
    } catch {
      // Pas encore de fichier : serveur éteint.
    }
    return { enabled: saved.enabled === true, allowChanges: saved.allowChanges === true, token: saved.token || null }
  }

  // Le jeton naît à la première écriture et ne change plus : la commande donnée à l'assistant reste valable.
  save(change) {
    const prefs = { ...this.read(), ...change }
    if (!prefs.token) prefs.token = crypto.randomBytes(32).toString('hex')
    fs.writeFileSync(this._file(), JSON.stringify(prefs, null, 2), { mode: 0o600 })
    return prefs
  }
}

module.exports = { McpPrefs }
