#!/usr/bin/env node
// Rejoue une partie d'Elite Dangerous sans le jeu : écrit un faux journal, ligne par ligne, comme le ferait le jeu.
//
//   node scripts/elite-replay.mjs <fichier> [--from <date>] [--delay <secondes>] [--out <dossier>]
//
// <fichier> :
//   - un journal du jeu (.log) : ses événements sont rejoués tels quels ;
//   - un itinéraire exporté depuis Tools (.json) : un saut est inventé vers chacune de ses étapes.
//
// --from  : date de début du direct (ex. 2026-12-22T22:43:00Z). Les événements d'avant sont écrits d'un coup, comme un
//           historique. Sans cette option, tout est rejoué en direct.
// --delay : attente entre deux événements, 3 secondes par défaut.
// --out   : dossier du faux journal, .local/elite/journal par défaut (non versionné).
//
// Dans Tools (Electron) : Elite Dangerous › Paramètres, choisir ce dossier comme dossier du journal.

import fs from 'node:fs'
import path from 'node:path'
import { parseArgs } from 'node:util'
import { fileURLToPath } from 'node:url'

const ROOT = path.join(path.dirname(fileURLToPath(import.meta.url)), '..')

const { values, positionals } = parseArgs({
  allowPositionals: true,
  options: {
    from: { type: 'string' },
    delay: { type: 'string', default: '3' },
    out: { type: 'string', default: path.join(ROOT, '.local', 'elite', 'journal') },
  },
})

const source = positionals[0]
const delayMs = Number(values.delay) * 1000
if (!source || Number.isNaN(delayMs) || (values.from && Number.isNaN(Date.parse(values.from)))) {
  console.error('usage : node scripts/elite-replay.mjs <journal.log | itineraire.json> [--from <date>] [--delay <secondes>] [--out <dossier>]')
  process.exit(1)
}

function readEvents(file) {
  const content = fs.readFileSync(file, 'utf8')
  if (!file.endsWith('.json')) return content.split('\n').filter(line => line.trim() !== '').map(line => JSON.parse(line))
  return JSON.parse(content).result.map(step => (
    { event: 'FSDJump', StarSystem: step.name, SystemAddress: Number(step.id64), StarPos: [0, 0, 0] }
  ))
}

// Nom attendu par Tools : la date de lancement du jeu, en heure locale.
function journalFileName() {
  const now = new Date()
  const pad = number => String(number).padStart(2, '0')
  const day = `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}`
  return `Journal.${day}T${pad(now.getHours())}${pad(now.getMinutes())}${pad(now.getSeconds())}.01.log`
}

function label(event) {
  return [event.event, event.StarSystem ?? event.SystemName ?? event.StationName].filter(Boolean).join(' · ')
}

const events = readEvents(source)
const isPast = event => Boolean(values.from) && Date.parse(event.timestamp) < Date.parse(values.from)
const past = events.filter(isPast)
const live = events.filter(event => !isPast(event))

fs.mkdirSync(values.out, { recursive: true })
const target = path.join(values.out, journalFileName())
fs.writeFileSync(target, past.map(event => `${JSON.stringify(event)}\n`).join(''))
console.log(`Faux journal : ${target}`)
console.log(`${past.length} événement(s) d'historique, ${live.length} à rejouer. Ctrl+C pour arrêter.`)

for (const event of live) {
  await new Promise(resolve => setTimeout(resolve, delayMs))
  // Daté de maintenant : Tools rattrape les sauts postérieurs à la dernière sauvegarde de l'itinéraire.
  const timestamp = `${new Date().toISOString().slice(0, 19)}Z`
  fs.appendFileSync(target, `${JSON.stringify({ ...event, timestamp })}\n`)
  console.log(`${timestamp}  ${label(event)}`)
}
console.log('Rejeu terminé.')
