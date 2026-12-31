import { defineStore } from 'pinia'
import { computed, ref, shallowRef, watch } from 'vue'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import type { GalaxyPosition } from '@/modules/EliteDangerous/search/types/search.types'
import { fetchCheapGoodsBuyers, fetchPowerplaySystems, fetchRareGoods, fetchServiceStations } from '../fetch/powerplay.fetch'
import type { ControlledState, OriginCheck, PowerplayObjective, PowerplaySystem, StationOffer, StationPlace, StationService } from '../types/powerplay.types'
import { findTask, type ContactStop, type PowerplayTask, type TaskMarket } from '../utils/powerplayTasks'
import { usePledgeStore } from './pledge.store'
import { usePowerplaySystemsStore } from './powerplaySystems.store'

const STORAGE_KEY = 'elite:powerplay-search'
const MAX_CONTACTS = 10

interface StoredChoice {
  // null : la Puissance du commandant en jeu.
  power: string | null
  // null : aucune tâche, l'objectif se choisit librement.
  task: string | null
  objective: PowerplayObjective
  states: ControlledState[]
}

export interface FoundPowerplaySystem {
  system: PowerplaySystem
  distance: number
}

function readChoice(): StoredChoice {
  try {
    const stored = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? '{}') as Partial<StoredChoice>
    return { power: stored.power ?? null, task: findTask(stored.task ?? null)?.code ?? null, objective: stored.objective ?? 'REINFORCEMENT', states: stored.states ?? [] }
  } catch {
    return { power: null, task: null, objective: 'REINFORCEMENT', states: [] }
  }
}

// Page « Powerplay » : critères gardés sur ce poste, résultats gardés quand on change de page.
export const usePowerplaySearchStore = defineStore('elitePowerplaySearch', () => {
  const navigation = useNavigationStore()
  const pledge = usePledgeStore()
  const shared = usePowerplaySystemsStore()

  const choice = ref<StoredChoice>(readChoice())
  // Départ tapé ; vide : position en jeu.
  const origin = ref<string | null>(null)
  // Système imposé par la mission ; vide : les plus proches.
  const imposed = ref<string | null>(null)
  const searching = ref(false)
  const searchedFrom = shallowRef<GalaxyPosition | null>(null)
  // Le départ convient-il ; null : système imposé.
  const originCheck = shallowRef<OriginCheck | null>(null)
  const originName = ref('')
  const searchedService = ref<StationService | null>(null)
  // Puissance des résultats affichés : le formulaire peut avoir changé depuis.
  const searchedPower = ref('')
  const foundIds = ref<number[]>([])
  // Tâche des résultats affichés, et passage par un contact qu'elle demande.
  const searchedTask = shallowRef<PowerplayTask | null>(null)
  const searchedContact = shallowRef<ContactStop | null>(null)
  // null : pas encore reçus, ou en échec, comme offers.
  const contacts = shallowRef<FoundPowerplaySystem[] | null>(null)
  // Stations où aller, par système.
  const places = shallowRef(new Map<number, StationPlace[]>())
  const offers = shallowRef<StationOffer[] | null>(null)
  let run = 0

  watch(choice, value => localStorage.setItem(STORAGE_KEY, JSON.stringify(value)), { deep: true })

  const power = computed({
    get: () => choice.value.power ?? pledge.power ?? '',
    set: (value: string) => { choice.value.power = value === pledge.power ? null : value },
  })
  const task = computed(() => findTask(choice.value.task))
  const typedOrigin = computed(() => origin.value?.trim() ?? '')
  const typedImposed = computed(() => imposed.value?.trim() ?? '')
  const canSearch = computed(() => power.value !== '' && (typedOrigin.value !== '' || navigation.currentSystem !== null))

  const found = computed<FoundPowerplaySystem[]>(() => {
    const from = searchedFrom.value
    if (!from) return []
    return foundIds.value.flatMap(id => {
      const system = shared.systems.get(id)
      return system ? [withDistance(system, from)] : []
    })
  })

  const withDistance = (system: PowerplaySystem, from: GalaxyPosition): FoundPowerplaySystem =>
    ({ system, distance: Math.hypot(system.x - from.x, system.y - from.y, system.z - from.z) })

  // Une nouvelle recherche remplace la précédente, même si celle-ci répond après.
  async function search() {
    const current = ++run
    const here = navigation.currentSystem
    const searched = power.value
    const system = typedImposed.value
    const originTyped = typedOrigin.value || (here?.name ?? '')
    const searchedFor = task.value
    // Le système actuel peut être inhabité, donc inconnu du serveur : sa position suffit.
    const fromHere = here !== null && (typedOrigin.value === '' || typedOrigin.value === here.name)
    searching.value = true
    try {
      const { data } = await fetchPowerplaySystems({
        power: searched,
        objective: choice.value.objective,
        states: choice.value.objective === 'ACQUISITION' ? [] : choice.value.states,
        service: searchedFor?.service?.(choice.value.objective) ?? null,
        inSpace: searchedFor?.inSpace ?? false,
        avoidAnarchy: searchedFor?.avoidAnarchy ?? false,
        system,
        origin: typedOrigin.value,
        position: fromHere ? { x: here.x, y: here.y, z: here.z } : null,
      })
      if (current !== run) return
      shared.put(data.systems)
      searchedFrom.value = data.origin
      searchedPower.value = searched
      originCheck.value = data.originCheck
      originName.value = data.originCheck?.systemName ?? originTyped
      foundIds.value = data.systems.map(system => system.systemAddress)
      const objective = system === '' ? choice.value.objective : objectiveIn(data.systems[0], searched)
      const service = searchedFor?.service?.(objective) ?? null
      const contact = searchedFor?.contact?.(objective) ?? null
      searchedTask.value = searchedFor
      searchedService.value = service
      searchedContact.value = contact
      offers.value = null
      contacts.value = null
      places.value = new Map()

      const market = searchedFor?.market ?? null
      const [foundOffers, foundPlaces, foundContacts] = await Promise.all([
        market && fetchOffers(market, data.origin, foundIds.value),
        // Les acheteurs à bas prix disent déjà dans quelle station vendre.
        service && market !== 'CHEAP_GOODS' ? fetchPlaces(foundIds.value, service, searchedFor?.inSpace ?? false) : [],
        contact && fetchContacts(searched, contact, data.origin),
      ])
      if (current !== run) return
      offers.value = foundOffers
      contacts.value = foundContacts && foundContacts.systems
      places.value = groupBySystem([...foundPlaces, ...foundContacts?.places ?? []])
    } finally {
      if (current === run) searching.value = false
    }
  }

  // Ce qu'on vient faire dans un système imposé dépend de qui le contrôle.
  function objectiveIn(system: PowerplaySystem, power: string): PowerplayObjective {
    if (system.controllingPower === null) return 'ACQUISITION'
    return system.controllingPower === power ? 'REINFORCEMENT' : 'UNDERMINING'
  }

  async function fetchOffers(market: TaskMarket, from: GalaxyPosition, systems: number[]): Promise<StationOffer[]> {
    if (market === 'RARE_GOODS') return (await fetchRareGoods(from)).data
    return systems.length === 0 ? [] : (await fetchCheapGoodsBuyers(systems)).data
  }

  async function fetchPlaces(systems: number[], service: StationService, inSpace: boolean): Promise<StationPlace[]> {
    return systems.length === 0 ? [] : (await fetchServiceStations(systems, service, inSpace)).data
  }

  // Contacts les plus proches du départ, dans les systèmes de la Puissance.
  async function fetchContacts(power: string, contact: ContactStop, from: GalaxyPosition) {
    const { data } = await fetchPowerplaySystems({
      power, objective: 'REINFORCEMENT', states: contact.states, service: 'PowerContact', inSpace: false, avoidAnarchy: false, system: '', origin: '', position: from,
    })
    const systems = data.systems.slice(0, MAX_CONTACTS).map(system => withDistance(system, from))
    return { systems, places: await fetchPlaces(systems.map(item => item.system.systemAddress), 'PowerContact', false) }
  }

  // Une station peut être reçue deux fois : dans les systèmes trouvés et parmi les contacts.
  function groupBySystem(received: StationPlace[]): Map<number, StationPlace[]> {
    const bySystem = new Map<number, StationPlace[]>()
    for (const place of received) {
      const known = bySystem.get(place.systemAddress) ?? []
      if (!known.some(item => item.marketId === place.marketId)) bySystem.set(place.systemAddress, [...known, place])
    }
    return bySystem
  }

  // Une tâche impose ses objectifs : le précédent n'est gardé que s'il en fait partie.
  function chooseTask(code: string | null) {
    choice.value.task = code
    const objectives = task.value?.objectives
    if (objectives && !objectives.includes(choice.value.objective)) choice.value.objective = objectives[0]
  }

  function toggleState(state: ControlledState) {
    const states = choice.value.states
    choice.value.states = states.includes(state) ? states.filter(item => item !== state) : [...states, state]
  }

  return { choice, origin, imposed, power, task, searching, searchedFrom, searchedPower, searchedTask, searchedContact, searchedService, originCheck, originName, offers, contacts, places, found, canSearch, search, chooseTask, toggleState }
})
