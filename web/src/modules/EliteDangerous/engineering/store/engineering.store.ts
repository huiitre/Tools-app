import { defineStore } from 'pinia'
import { ref } from 'vue'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { RoleCode } from '@/modules/Auth/types/auth.types'
import * as engineeringFetch from '../fetch/engineering.fetch'
import type { CommanderEngineering, CommanderShip, EngineeringObservation, MaterialStock, SoldShip } from '../types/engineering.types'

const FLUSH_DELAY_MS = 2000

interface Pending {
  commanderName: string
  observation: EngineeringObservation
  ships: Map<number, CommanderShip>
  soldShips: Map<number, SoldShip>
}

// Journal et fichier du jeu sont lus à part : le plus ancien peut arriver en dernier.
function newest<T extends { at: string }>(seen: T | null | undefined, known: T | null): T | null {
  if (!seen) return known
  return known && known.at > seen.at ? known : seen
}

// Ingénierie : ce qui est lu dans le jeu part à l'API, qui garde l'état du commandant. Les relevés s'accumulent
// 2 s (un farm écrit un ramassage toutes les quelques secondes) : seul le dernier de chaque sorte est envoyé.
export const useEngineeringStore = defineStore('eliteEngineering', () => {
  const states = ref<CommanderEngineering[]>([])
  // Matériaux du commandant en jeu, affichés sans attendre l'API ; null tant que le journal n'en a rien dit.
  const materials = ref<MaterialStock | null>(null)

  let pending = new Map<string, Pending>()
  let timer: ReturnType<typeof setTimeout> | null = null
  // Envois l'un après l'autre : une réponse lente ne doit pas remplacer un état plus récent.
  let sending: Promise<void> = Promise.resolve()

  function observe(commanderFid: string, commanderName: string, seen: Partial<EngineeringObservation>) {
    const current = pending.get(commanderFid) ?? {
      commanderName,
      observation: { materials: null, shipLocker: null, cargo: null, engineers: null, ships: [], soldShips: [] },
      ships: new Map(),
      soldShips: new Map(),
    }
    current.commanderName = commanderName
    current.observation = {
      ...current.observation,
      materials: seen.materials ?? current.observation.materials,
      shipLocker: newest(seen.shipLocker, current.observation.shipLocker),
      cargo: newest(seen.cargo, current.observation.cargo),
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
    pending.set(commanderFid, current)
    if (seen.materials) materials.value = seen.materials

    if (timer) clearTimeout(timer)
    timer = setTimeout(() => {
      timer = null
      sending = sending.then(send)
    }, FLUSH_DELAY_MS)
  }

  function resetObservations() {
    pending = new Map()
    materials.value = null
    if (timer) clearTimeout(timer)
    timer = null
  }

  async function send() {
    const batch = pending
    pending = new Map()
    // Écrire demande le rôle User dans le module ; un compte en lecture seule n'envoie rien.
    if (!useAuthStore().hasModuleAccess('elite_dangerous', RoleCode.USER)) return
    for (const [fid, item] of batch) {
      const observation = { ...item.observation, ships: [...item.ships.values()], soldShips: [...item.soldShips.values()] }
      try {
        replace((await engineeringFetch.recordEngineeringState(fid, item.commanderName, observation)).data)
      } catch (e) {
        // L'historique est relu au prochain démarrage et chaque relevé porte tout son contenu : rien n'est perdu.
        console.warn('[EliteEngineering] Envoi impossible, refait au prochain relevé ou démarrage', e)
      }
    }
  }

  function replace(updated: CommanderEngineering) {
    states.value = [updated, ...states.value.filter(item => item.commanderFid !== updated.commanderFid)]
  }

  return { states, materials, observe, resetObservations }
})
