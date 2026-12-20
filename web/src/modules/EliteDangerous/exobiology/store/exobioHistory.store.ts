import { defineStore } from 'pinia'
import type { Commander, ExobioDeathRecord, ExobioSaleRecord, ExobioSampleRecord } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'
import * as exobiologyFetch from '@/modules/EliteDangerous/exobiology/fetch/exobiology.fetch'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { RoleCode } from '@/modules/Auth/types/auth.types'
import { useCommanderStore } from '@/modules/EliteDangerous/commander/store/commander.store'

const FLUSH_DELAY_MS = 2000
// L'API refuse plus de 1 000 lignes par appel.
const BATCH_SIZE = 500

interface PendingHistory {
  samples: ExobioSampleRecord[]
  sales: ExobioSaleRecord[]
  deaths: ExobioDeathRecord[]
}

// Historique d'exobiologie à envoyer à l'API (statistiques), rangé par commandant (FID). Tout l'historique du journal
// est renvoyé à chaque démarrage : l'API ignore ce qu'elle a déjà, ce qui rattrape ce qui a été fait Tools fermé ou
// hors connexion. Un envoi raté n'est pas retenté : le démarrage suivant le refait.
export const useExobioHistoryStore = defineStore('eliteExobioHistory', () => {
  let pending = new Map<string, PendingHistory>()
  const commanderStore = useCommanderStore()
  // Dernier nom vu pour chaque FID : un commandant renommé est envoyé sous son nom actuel, même pour ses anciennes lignes.
  const names = new Map<string, string>()
  let timer: ReturnType<typeof setTimeout> | null = null

  function pendingOf(fid: string): PendingHistory {
    let history = pending.get(fid)
    if (!history) {
      history = { samples: [], sales: [], deaths: [] }
      pending.set(fid, history)
    }
    return history
  }

  // Chaque ligne est rangée sous son commandant ; son nom actuel remplace l'ancien.
  function addSample(commander: Commander, record: ExobioSampleRecord) {
    names.set(commander.fid, commander.name)
    pendingOf(commander.fid).samples.push(record)
    scheduleFlush()
  }

  function addSales(commander: Commander, records: ExobioSaleRecord[]) {
    names.set(commander.fid, commander.name)
    pendingOf(commander.fid).sales.push(...records)
    scheduleFlush()
  }

  function addDeath(commander: Commander, record: ExobioDeathRecord) {
    names.set(commander.fid, commander.name)
    pendingOf(commander.fid).deaths.push(record)
    scheduleFlush()
  }

  // Le commandant en jeu donne le nom le plus récent, même renommé après ses derniers prélèvements.
  function nameOf(fid: string): string {
    const current = commanderStore.commander
    return current?.fid === fid ? current.name : names.get(fid) ?? fid
  }

  function reset() {
    pending = new Map()
    names.clear()
    if (timer) clearTimeout(timer)
    timer = null
  }

  // Regroupe la relecture de l'historique (milliers d'événements d'un coup) en quelques appels.
  function scheduleFlush() {
    if (timer) clearTimeout(timer)
    timer = setTimeout(() => void flush(), FLUSH_DELAY_MS)
  }

  async function flush() {
    timer = null
    const toSend = pending
    pending = new Map()
    // Écrire demande le rôle User dans le module ; un compte en lecture seule n'envoie rien.
    if (!useAuthStore().hasModuleAccess('elite_dangerous', RoleCode.USER)) return
    try {
      for (const [fid, history] of toSend) {
        const commander = { fid, name: nameOf(fid) }
        for (const chunk of chunks(history.samples)) await exobiologyFetch.recordSamples(commander, chunk)
        for (const chunk of chunks(history.sales)) await exobiologyFetch.recordSales(commander, chunk)
        for (const chunk of chunks(history.deaths)) await exobiologyFetch.recordDeaths(commander, chunk)
      }
    } catch (e) {
      console.warn('[EliteExobio] Envoi de l\'historique impossible, rattrapé au prochain démarrage', e)
    }
  }

  return { addSample, addSales, addDeath, reset, flush }
})

function chunks<T>(items: T[]): T[][] {
  const result: T[][] = []
  for (let start = 0; start < items.length; start += BATCH_SIZE) result.push(items.slice(start, start + BATCH_SIZE))
  return result
}
