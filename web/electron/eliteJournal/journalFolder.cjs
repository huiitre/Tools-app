const fs = require('fs')
const path = require('path')

const STEAM_APP_ID = '359320'
const GAME_FOLDER = path.join('Saved Games', 'Frontier Developments', 'Elite Dangerous')
const JOURNAL_FILE = /^Journal\.(\d{4}-\d{2}-\d{2}T\d{6})\.\d{2}\.log$/

// Le nom porte la date de lancement du jeu : l'ordre alphabétique est l'ordre chronologique.
function listJournalFiles(folder) {
  try {
    return fs.readdirSync(folder).filter(name => JOURNAL_FILE.test(name)).sort()
  } catch {
    return []
  }
}

// Une session = un lancement du jeu ; un long journal est découpé en plusieurs fichiers de même date.
function sessionOf(fileName) {
  return JOURNAL_FILE.exec(fileName)[1]
}

function isFolder(folder) {
  try {
    return fs.statSync(folder).isDirectory()
  } catch {
    return false
  }
}

// Steam peut installer le jeu sur un autre disque : ses bibliothèques sont listées dans ce fichier.
function steamLibraries(steamRoot) {
  try {
    const content = fs.readFileSync(path.join(steamRoot, 'steamapps', 'libraryfolders.vdf'), 'utf8')
    return [...content.matchAll(/"path"\s+"([^"]+)"/g)].map(match => match[1])
  } catch {
    return []
  }
}

function linuxCandidates(home) {
  const steamRoots = [
    path.join(home, '.steam', 'steam'),
    path.join(home, '.local', 'share', 'Steam'),
    path.join(home, '.var', 'app', 'com.valvesoftware.Steam', '.local', 'share', 'Steam'),
  ]
  const libraries = steamRoots.flatMap(root => [root, ...steamLibraries(root)])
  return libraries.map(library =>
    path.join(library, 'steamapps', 'compatdata', STEAM_APP_ID, 'pfx', 'drive_c', 'users', 'steamuser', GAME_FOLDER))
}

// Dossier du jeu trouvé tout seul, ou null. Plusieurs installations : celle jouée en dernier.
function detectJournalFolder(platform, home) {
  const candidates = platform === 'win32' ? [path.join(home, GAME_FOLDER)] : linuxCandidates(home)
  let best = null
  let bestFile = ''
  for (const folder of candidates) {
    if (!isFolder(folder)) continue
    const lastFile = listJournalFiles(folder).at(-1) ?? ''
    if (best === null || lastFile > bestFile) {
      best = folder
      bestFile = lastFile
    }
  }
  return best
}

module.exports = { detectJournalFolder, isFolder, listJournalFiles, sessionOf }
