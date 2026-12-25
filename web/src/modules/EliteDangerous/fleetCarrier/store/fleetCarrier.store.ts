import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { RoleCode } from '@/modules/Auth/types/auth.types'
import { useCommanderStore } from '@/modules/EliteDangerous/commander/store/commander.store'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import * as fleetCarrierFetch from '../fetch/fleetCarrier.fetch'
import type { CarrierObservation, CarrierPosition, CarrierRouteStep, FleetCarrier } from '../types/fleetCarrier.types'

const FLUSH_DELAY_MS = 2000

interface ObservedCarrier {
  commanderName: string
  observation: CarrierObservation
}

// Fleet carrier : ce qui est lu dans le jeu part à l'API, qui rend l'état complet (coûts, prévisions, itinéraire).
// Tout l'historique est relu à chaque démarrage : seul le dernier relevé de chaque sorte est envoyé, l'API ignore ce
// qu'elle a déjà.
export const useFleetCarrierStore = defineStore('eliteFleetCarrier', () => {
  const carriers = ref<FleetCarrier[]>([])
  const commanderStore = useCommanderStore()
  const navigation = useNavigationStore()

  // Carrier du commandant en jeu ; sans journal, le dernier mis à jour.
  const carrier = computed<FleetCarrier | null>(() => {
    const commander = commanderStore.commander
    if (!commander) return carriers.value[0] ?? null
    return carriers.value.find(item => item.commanderFid === commander.fid) ?? null
  })

  let toSend = new Map<string, ObservedCarrier>()
  let timer: ReturnType<typeof setTimeout> | null = null
  // Envois l'un après l'autre : une réponse lente ne doit pas remplacer un état plus récent.
  let sending: Promise<void> = Promise.resolve()

  function observe(commanderFid: string, commanderName: string, observation: CarrierObservation) {
    toSend.set(commanderFid, { commanderName, observation })
    if (timer) clearTimeout(timer)
    timer = setTimeout(() => {
      timer = null
      sending = sending.then(send)
    }, FLUSH_DELAY_MS)
  }

  function resetObservations() {
    toSend = new Map()
    if (timer) clearTimeout(timer)
    timer = null
  }

  async function send() {
    const batch = toSend
    toSend = new Map()
    // Écrire demande le rôle User dans le module ; un compte en lecture seule n'envoie rien.
    if (!useAuthStore().hasModuleAccess('elite_dangerous', RoleCode.USER)) return
    for (const [fid, observed] of batch) {
      const observation = { ...observed.observation, position: withKnownCoordinates(observed.observation.position) }
      try {
        replace((await fleetCarrierFetch.recordFleetCarrier(fid, observed.commanderName, observation)).data)
      } catch (e) {
        // Le relevé suivant porte tout l'état : rien n'est perdu.
        console.warn('[EliteFleetCarrier] Envoi impossible, refait au prochain relevé ou démarrage', e)
      }
    }
  }

  // Le journal ne donne pas les coordonnées du carrier, mais celles des systèmes où le commandant est passé.
  function withKnownCoordinates(position: CarrierPosition | null): CarrierPosition | null {
    if (!position) return null
    const visited = navigation.arrivals.find(arrival => arrival.system.id64 === position.systemAddress)?.system
    return visited ? { ...position, x: visited.x, y: visited.y, z: visited.z } : position
  }

  function replace(updated: FleetCarrier) {
    carriers.value = [updated, ...carriers.value.filter(item => item.id !== updated.id)]
  }

  async function load() {
    carriers.value = (await fleetCarrierFetch.fetchFleetCarriers()).data
  }

  async function importRoute(id: number, file: File) {
    replace((await fleetCarrierFetch.importCarrierRoute(id, file)).data)
  }

  async function followPlannedRoute(id: number, steps: CarrierRouteStep[]) {
    replace((await fleetCarrierFetch.followPlannedCarrierRoute(id, steps)).data)
  }

  async function abandonRoute(id: number) {
    await fleetCarrierFetch.abandonCarrierRoute(id)
    carriers.value = carriers.value.map(item => item.id === id ? { ...item, route: null } : item)
  }

  return { carriers, carrier, observe, resetObservations, load, importRoute, followPlannedRoute, abandonRoute }
})
