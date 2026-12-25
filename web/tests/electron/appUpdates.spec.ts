import { EventEmitter } from 'node:events'
import { createRequire } from 'node:module'
import { beforeEach, expect, it } from 'vitest'

const { AppUpdates } = createRequire(import.meta.url)('../../electron/update/AppUpdates.cjs')
const logger = { info() {}, warn() {}, error() {}, debug() {} }

// Dépôt simulé : `published` est la dernière version en ligne.
class FakeUpdater extends EventEmitter {
  published = '2.97.0'
  checks = 0
  finish: () => void = () => {}
  fail: () => void = () => {}

  async checkForUpdates() {
    this.checks++
    this.emit('update-available', { version: this.published })
  }

  downloadUpdate() {
    const version = this.published
    return new Promise<void>((resolve, reject) => {
      this.finish = () => { this.emit('update-downloaded', { version }); resolve() }
      this.fail = () => reject(new Error('coupure'))
    })
  }
}

let updater: FakeUpdater
let sent: string[]
let updates: { check(): Promise<void>; download(): Promise<void> }

beforeEach(() => {
  updater = new FakeUpdater()
  sent = []
  updates = new AppUpdates(updater, logger, (channel: string, payload?: unknown) => sent.push(`${channel} ${payload ?? ''}`.trim()))
})

it('propose une version plus récente que celle déjà trouvée', async () => {
  await updates.check()
  updater.published = '2.98.0'
  await updates.check()
  expect(sent).toEqual(['update-available 2.97.0', 'update-available 2.98.0'])
})

it('ne cherche pas pendant un téléchargement, puis reconnaît la version téléchargée', async () => {
  const download = updates.download()
  await updates.check()
  expect(updater.checks).toBe(0)
  updater.finish()
  await download
  await updates.check()
  updater.published = '2.98.0'
  await updates.check()
  expect(sent).toEqual(['update-downloaded 2.97.0', 'update-downloaded 2.97.0', 'update-available 2.98.0'])
})

it('reprend la recherche après un téléchargement échoué', async () => {
  const download = updates.download()
  updater.fail()
  await download
  await updates.check()
  expect(sent).toEqual(['download-failed', 'update-available 2.97.0'])
})
