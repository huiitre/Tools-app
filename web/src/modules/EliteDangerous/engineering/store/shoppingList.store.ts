import { defineStore } from 'pinia'
import { computed, ref, watch } from 'vue'
import toast from '@/services/toast'
import { useCommanderStore } from '@/modules/EliteDangerous/commander/store/commander.store'
import { useCommanderSyncStore } from '@/modules/EliteDangerous/commander/store/commanderSync.store'
import { useFrenchNamesStore } from '@/modules/EliteDangerous/frenchNames/store/frenchNames.store'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { useFleetStore } from '@/modules/EliteDangerous/ship/store/fleet.store'
import { shipTypeLabel } from '@/modules/EliteDangerous/ship/utils/shipNames'
import * as engineeringFetch from '../fetch/engineering.fetch'
import type { EngineerPlan, ShoppingList } from '../types/engineering.types'
import { useEngineeringPlanStore } from './engineeringPlan.store'
import { useEngineeringViewStore } from './engineeringView.store'
import { useMaterialTradersStore } from './materialTraders.store'
import { useShipBuildsStore } from './shipBuilds.store'

// Liste de courses de l'onglet choisi, commune à la page et à l'overlay : tenue à jour tant que l'un des deux est affiché.
export const useShoppingListStore = defineStore('eliteShoppingList', () => {
  const plan = useEngineeringPlanStore()
  const view = useEngineeringViewStore()
  const commander = useCommanderStore()
  const sync = useCommanderSyncStore()
  const fleet = useFleetStore()
  const shipBuilds = useShipBuildsStore()
  const frenchNames = useFrenchNamesStore()
  const navigation = useNavigationStore()
  const traders = useMaterialTradersStore()

  // Une par commandant du compte.
  const lists = ref<ShoppingList[]>([])
  const plans = ref<EngineerPlan[]>([])
  const list = computed(() => lists.value.find(candidate => candidate.commanderFid === commander.shownFid) ?? null)
  // Ordre de passage du même onglet, calculé sur le même stock.
  const engineerPlan = computed(() => plans.value.find(candidate => candidate.commanderFid === commander.shownFid) ?? null)
  // Nom de l'onglet choisi ; vide tant que le vaisseau ou le projet n'est pas chargé.
  const filterLabel = computed(() => {
    const { shipId, buildId } = view.shoppingFilter
    if (view.unfiltered) return 'Tout'
    if (buildId !== null) {
      const build = shipBuilds.builds.find(candidate => candidate.id === buildId)
      return build ? `Projet ${build.name}` : ''
    }
    const ship = fleet.ships.find(candidate => candidate.shipId === shipId)
    return ship ? shipTypeLabel(ship.type) : ''
  })
  let latest = 0

  // Relue à chaque ramassage en jeu : seule la réponse de la dernière demande compte.
  async function load() {
    const request = ++latest
    const { shipId, buildId } = view.shoppingFilter
    try {
      await loadNames()
      const [{ data }, planResponse] = await Promise.all([
        engineeringFetch.fetchShoppingLists(shipId, buildId),
        engineeringFetch.fetchEngineerPlans(navigation.currentSystem, { shipId, buildId }),
      ])
      if (request !== latest) return
      const shown = data.find(candidate => candidate.commanderFid === commander.shownFid)
      // Dernière ligne du vaisseau ou du projet retirée : son onglet n'existe plus.
      if (!view.unfiltered && !shown?.lines.length) view.showEverything()
      else {
        lists.value = data
        plans.value = planResponse.data
      }
    } catch {
      if (request === latest) toast.error('Erreur lors du calcul de la liste de courses')
    }
  }

  // Overlay rouvert sans passer par la page Ingénierie : commandant, vaisseaux et projets pas encore lus.
  async function loadNames() {
    if (!fleet.fleet) await sync.loadProfiles()
    const { buildId } = view.shoppingFilter
    if (buildId !== null && !shipBuilds.builds.some(build => build.id === buildId)) await shipBuilds.load()
  }

  function clear() {
    latest++
    lists.value = []
    plans.value = []
  }

  // Onglet choisi, wishlist changée, stock et rangs enregistrés, noms français appris, ou nouveau système.
  watch([
    () => view.shoppingShown, () => view.shoppingFilter, () => plan.wishlist, () => plan.craftWishes, () => sync.saved, () => frenchNames.learned,
    () => navigation.currentSystem,
  ], ([shown]) => {
    if (shown) void load()
  })

  // Échanges à faire changés sans avoir bougé ; un saut est suivi par le journal.
  watch(() => [...new Set(list.value?.trades.map(trade => trade.family))].join(), (families) => {
    if (families) void traders.load(navigation.currentSystem)
  })

  return { list, engineerPlan, filterLabel, clear }
})
