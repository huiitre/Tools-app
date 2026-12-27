import { defineStore } from 'pinia'
import { computed, ref, watch } from 'vue'
import toast from '@/services/toast'
import { useFrenchNamesStore } from '@/modules/EliteDangerous/frenchNames/store/frenchNames.store'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import * as engineeringFetch from '../fetch/engineering.fetch'
import type { ShoppingFilter, ShoppingList } from '../types/engineering.types'
import { useEngineeringStore } from './engineering.store'
import { useEngineeringPlanStore } from './engineeringPlan.store'
import { useMaterialTradersStore } from './materialTraders.store'

const EVERYTHING: ShoppingFilter = { shipId: null, buildId: null, label: 'Tout' }

// Liste de courses de l'onglet choisi, commune à la page et à l'overlay : tenue à jour tant que l'un des deux est affiché.
export const useShoppingListStore = defineStore('eliteShoppingList', () => {
  const plan = useEngineeringPlanStore()
  const engineering = useEngineeringStore()
  const frenchNames = useFrenchNamesStore()
  const navigation = useNavigationStore()
  const traders = useMaterialTradersStore()

  const pageShown = ref(false)
  const overlayShown = ref(false)
  const filter = ref<ShoppingFilter>(EVERYTHING)
  const lists = ref<ShoppingList[]>([])
  const unfiltered = computed(() => filter.value.shipId === null && filter.value.buildId === null)
  let latest = 0

  function showEverything() {
    filter.value = EVERYTHING
  }

  // Relue à chaque ramassage en jeu : seule la réponse de la dernière demande compte.
  async function load() {
    const request = ++latest
    try {
      const { data } = await engineeringFetch.fetchShoppingLists(filter.value.shipId, filter.value.buildId)
      if (request !== latest) return
      // Dernière ligne du vaisseau ou du projet retirée : son onglet n'existe plus.
      if (!unfiltered.value && data.every(list => list.lines.length === 0)) showEverything()
      else lists.value = data
    } catch {
      if (request === latest) toast.error('Erreur lors du calcul de la liste de courses')
    }
  }

  // Onglet choisi, wishlist changée, stock et rangs relus en jeu, ou noms français appris.
  watch([
    () => pageShown.value || overlayShown.value, filter, () => plan.wishlist, () => plan.craftWishes, () => engineering.states, () => frenchNames.learned,
  ], ([shown]) => {
    if (shown) void load()
  })

  // Échanges à faire changés sans avoir bougé ; un saut est suivi par le journal.
  watch(() => [...new Set(lists.value.flatMap(list => list.trades.map(trade => trade.family)))].join(), (families) => {
    if (families) void traders.load(navigation.currentSystem)
  })

  return { pageShown, overlayShown, filter, unfiltered, lists, showEverything }
})
