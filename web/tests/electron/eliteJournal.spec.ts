import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import { createRequire } from 'module'
import fs from 'fs'
import os from 'os'
import path from 'path'

const require = createRequire(import.meta.url)
const { JournalReader } = require('../../electron/eliteJournal/JournalReader.cjs')
const { JournalService } = require('../../electron/eliteJournal/JournalService.cjs')
const { detectJournalFolder } = require('../../electron/eliteJournal/journalFolder.cjs')

const OLD = 'Journal.2026-12-12T232052.01.log'
const CURRENT = 'Journal.2026-12-13T145800.01.log'
const CURRENT_PART_2 = 'Journal.2026-12-13T145800.02.log'
const NEXT = 'Journal.2026-12-13T200000.01.log'

const jump = (system: string) => `{ "timestamp":"2026-12-12T04:59:04Z", "event":"FSDJump", "StarSystem":"${system}" }\r\n`

let folder: string
let reader: any
let batches: any[]

function write(file: string, content: string) {
  fs.appendFileSync(path.join(folder, file), content)
}

const systems = (batch: any) => batch.events.map((e: any) => e.StarSystem)

beforeEach(() => {
  folder = fs.mkdtempSync(path.join(os.tmpdir(), 'elite-journal-'))
  batches = []
  reader = new JournalReader(folder)
  reader.on('batch', (batch: any) => batches.push(batch))
})

afterEach(() => {
  reader.stop()
  fs.rmSync(folder, { recursive: true, force: true })
})

describe('JournalReader', () => {
  it('relit toute la dernière session, sans la précédente', async () => {
    write(OLD, jump('Ancien'))
    write(CURRENT, jump('A'))
    write(CURRENT_PART_2, jump('B'))
    await reader.poll()
    expect(batches.map(systems)).toEqual([['A'], ['B']])
    expect(batches.map(b => b.sessionStart)).toEqual([true, false])
    expect(batches.every(b => b.live === false)).toBe(true)
  })

  it('transmet en direct les lignes ajoutées ensuite, une seule fois', async () => {
    write(CURRENT, jump('A'))
    await reader.poll()
    write(CURRENT, jump('B'))
    await reader.poll()
    await reader.poll()
    expect(batches.map(systems)).toEqual([['A'], ['B']])
    expect(batches[1]).toMatchObject({ sessionStart: false, live: true })
  })

  it('attend la fin d’une ligne en cours d’écriture, même coupée dans un caractère accentué', async () => {
    const line = Buffer.from(jump('Éridan'))
    const cut = line.indexOf(Buffer.from('É')) + 1
    fs.writeFileSync(path.join(folder, CURRENT), line.subarray(0, cut))
    await reader.poll()
    fs.appendFileSync(path.join(folder, CURRENT), line.subarray(cut))
    await reader.poll()
    expect(batches.map(systems)).toEqual([[], ['Éridan']])
  })

  it('ouvre une nouvelle session quand le jeu est relancé, sans perdre la fin de la précédente', async () => {
    write(CURRENT, jump('A'))
    await reader.poll()
    write(CURRENT, jump('B'))
    write(NEXT, jump('C'))
    await reader.poll()
    expect(batches.slice(1).map(systems)).toEqual([['B'], ['C']])
    expect(batches[2]).toMatchObject({ sessionStart: true, live: true })
  })

  it('ignore une ligne illisible et garde tous les champs des autres', async () => {
    write(CURRENT, 'pas du json\r\n' + '{ "timestamp":"t", "event":"Inconnu", "Champ":{ "x":1 } }\r\n')
    await reader.poll()
    expect(batches[0].events).toEqual([{ timestamp: 't', event: 'Inconnu', Champ: { x: 1 } }])
  })

  it('ne transmet plus rien une fois arrêté', async () => {
    write(CURRENT, jump('A'))
    const polling = reader.poll()
    reader.stop()
    await polling
    expect(batches).toEqual([])
  })
})

describe('detectJournalFolder', () => {
  const game = path.join('steamapps', 'compatdata', '359320', 'pfx', 'drive_c', 'users', 'steamuser',
    'Saved Games', 'Frontier Developments', 'Elite Dangerous')

  it('trouve le jeu sur un autre disque Steam et préfère le plus récent', () => {
    const steam = path.join(folder, '.steam', 'steam')
    const disk = path.join(folder, 'disque')
    fs.mkdirSync(path.join(steam, game), { recursive: true })
    fs.mkdirSync(path.join(disk, game), { recursive: true })
    fs.writeFileSync(path.join(steam, 'steamapps', 'libraryfolders.vdf'), `"0" { "path"\t\t"${disk}" }`)
    fs.writeFileSync(path.join(steam, game, OLD), '')
    fs.writeFileSync(path.join(disk, game, CURRENT), '')
    expect(detectJournalFolder('linux', folder)).toBe(path.join(disk, game))
  })

  it('ne trouve rien sans installation', () => {
    expect(detectJournalFolder('linux', folder)).toBeNull()
  })
})

describe('JournalService', () => {
  it('refuse un dossier inexistant et lit celui choisi', async () => {
    let saved: string | null = null
    const prefs = { getFolder: () => saved, setFolder: (value: string | null) => { saved = value; return true } }
    const service = new JournalService(prefs, folder, { onBatch: (b: any) => batches.push(b), onStatus: () => {} })
    write(CURRENT, jump('A'))

    expect((await service.setFolder(path.join(folder, 'absent'))).success).toBe(false)
    expect(saved).toBeNull()

    expect((await service.setFolder(folder)).success).toBe(true)
    expect(service.getStatus()).toEqual({ state: 'reading', folder, customFolder: folder, file: CURRENT })
    expect(batches.map(systems)).toEqual([['A']])
    service.stop()
  })
})
