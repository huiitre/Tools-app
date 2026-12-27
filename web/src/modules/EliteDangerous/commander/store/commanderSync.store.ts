import { defineStore } from 'pinia'
import { ref } from 'vue'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { RoleCode } from '@/modules/Auth/types/auth.types'
import { useFleetStore } from '@/modules/EliteDangerous/ship/store/fleet.store'
import type { CommanderShip, SoldShip } from '@/modules/EliteDangerous/ship/types/ship.types'
import * as commanderFetch from '../fetch/commander.fetch'
import type { CommanderObservation } from '../types/commander.types'
import { useCommanderStore } from './commander.store'
import { useEngineersStore } from './engineers.store'

const FLUSH_DELAY_MS = 2000

interface Pending {
  commanderName: string
  observation: CommanderObservation
  ships: Map<number, CommanderShip>
  soldShips: Map<number, SoldShip>
}

// Envoi à l'API de ce qui change en jeu, et relecture de ce qu'elle en sait. Les relevés s'accumulent 2 s (un farm écrit
// un ramassage toutes les quelques secondes) : seul le dernier de chaque sorte est envoyé.
export const useCommanderSyncStore = defineStore('eliteCommanderSync', () => {
  // Change à chaque état enregistré : ce que l'API en calcule (liste de courses, ordre de passage) est à relire.
  const saved = ref(0)

  const commanderStore = useCommanderStore()
  let pending = new Map<string, Pending>()
  let timer: ReturnType<typeof setTimeout> | null = null
  // Envois l'un après l'autre : une réponse lente ne doit pas remplacer un état plus récent.
  let sending: Promise<void> = Promise.resolve()
  let latestLoad = 0

  // Relevé du commandant en jeu ; rien n'est gardé tant qu'il est inconnu.
  function observe(seen: Partial<CommanderObservation>) {
    const commander = commanderStore.commander
    if (!commander) return
    const current = pending.get(commander.fid) ?? {
      commanderName: commander.name,
      observation: { materials: null, shipLocker: null, cargo: null, engineers: null, ships: [], soldShips: [] },
      ships: new Map(),
      soldShips: new Map(),
    }
    current.commanderName = commander.name
    current.observation = {
      ...current.observation,
      materials: seen.materials ?? current.observation.materials,
      shipLocker: seen.shipLocker ?? current.observation.shipLocker,
      cargo: seen.cargo ?? current.observation.cargo,
      engineers: seen.engineers ?? current.observation.engineers,
    }
    for (const ship of seen.ships ?? []) {
      // Un passage au hangar (sans équipement ni immatriculation) ne fait pas oublier ce qui attend l'envoi.
      const waiting = current.ships.get(ship.shipId)
      current.ships.set(ship.shipId, {
        ...ship,
        name: ship.name ?? waiting?.name ?? null,
        ident: ship.ident ?? waiting?.ident ?? null,
        modules: ship.modules ?? waiting?.modules ?? null,
      })
    }
    for (const sold of seen.soldShips ?? []) current.soldShips.set(sold.shipId, sold)
    pending.set(commander.fid, current)

    if (timer) clearTimeout(timer)
    timer = setTimeout(() => {
      timer = null
      sending = sending.then(send)
    }, FLUSH_DELAY_MS)
  }

  function reset() {
    pending = new Map()
    if (timer) clearTimeout(timer)
    timer = null
  }

  async function send() {
    const batch = pending
    pending = new Map()
    // Écrire demande le rôle User dans le module ; un compte en lecture seule n'envoie rien.
    if (!useAuthStore().hasModuleAccess('elite_dangerous', RoleCode.USER)) return
    let profileChanged = false
    for (const [fid, item] of batch) {
      const observation = { ...item.observation, ships: [...item.ships.values()], soldShips: [...item.soldShips.values()] }
      try {
        await commanderFetch.recordCommanderState(fid, item.commanderName, observation)
        saved.value++
        if (observation.engineers || observation.ships.length > 0 || observation.soldShips.length > 0) profileChanged = true
      } catch (e) {
        // L'historique est relu au prochain démarrage et chaque relevé porte tout son contenu : rien n'est perdu.
        console.warn('[EliteCommander] Envoi impossible, refait au prochain relevé ou démarrage', e)
      }
    }
    if (!profileChanged) return
    try {
      await loadProfiles()
    } catch (e) {
      console.warn('[EliteCommander] Vaisseaux et ingénieurs relus au prochain relevé', e)
    }
  }

  // Vaisseaux et ingénieurs enregistrés, chacun rangé dans son store ; seule la dernière demande compte.
  async function loadProfiles() {
    const request = ++latestLoad
    const { data } = await commanderFetch.fetchCommanderProfiles()
    if (request !== latestLoad) return
    commanderStore.setLastKnown(data[0]?.commanderFid ?? null)
    useFleetStore().setFleets(data.map(({ commanderFid, ships }) => ({ commanderFid, ships })))
    for (const { commanderFid, engineers } of data) {
      if (engineers) useEngineersStore().setEngineers({ commanderFid, ...engineers })
    }
  }

  // Compte déconnecté : une réponse encore en route est ignorée.
  function clear() {
    reset()
    latestLoad++
    commanderStore.setLastKnown(null)
    useFleetStore().clear()
    useEngineersStore().clear()
  }

  return { saved, observe, reset, loadProfiles, clear }
})
