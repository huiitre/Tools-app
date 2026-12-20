const fs = require('fs')
const { execFile } = require('child_process')
const { EventEmitter } = require('events')

const GAME_EXE = 'elitedangerous64.exe'
const POLL_MS = 5000

// Nom de l'exécutable d'un chemin Linux ou Windows (Proton garde le chemin « Z:\…\EliteDangerous64.exe »).
function exeName(path) {
  return path.split(/[\\/]/).pop().toLowerCase()
}

// Linux : seul le premier argument compte, WatchDog64.exe cite aussi le jeu dans les siens.
function isRunningOnLinux() {
  for (const pid of fs.readdirSync('/proc')) {
    if (!/^\d+$/.test(pid)) continue
    try {
      const first = fs.readFileSync(`/proc/${pid}/cmdline`, 'latin1').split('\0')[0]
      if (exeName(first) === GAME_EXE) return true
    } catch {
      // Processus terminé entre la liste et la lecture.
    }
  }
  return false
}

function isRunningOnWindows() {
  return new Promise((resolve) => {
    execFile('tasklist', ['/FI', `IMAGENAME eq ${GAME_EXE}`, '/NH'], { windowsHide: true }, (error, stdout) => {
      resolve(!error && stdout.toLowerCase().includes(GAME_EXE))
    })
  })
}

// Signale « running » (booléen) à chaque changement : jeu lancé ou fermé, plantage compris.
class GameProcessWatcher extends EventEmitter {
  constructor(platform = process.platform) {
    super()
    this.platform = platform
    this.running = null
    this.timer = null
  }

  start() {
    if (this.timer) return
    this._check()
    this.timer = setInterval(() => this._check(), POLL_MS)
  }

  stop() {
    clearInterval(this.timer)
    this.timer = null
    this.running = null
  }

  async _check() {
    const running = this.platform === 'win32' ? await isRunningOnWindows() : isRunningOnLinux()
    if (running === this.running) return
    this.running = running
    this.emit('running', running)
  }
}

module.exports = { GameProcessWatcher, exeName }
