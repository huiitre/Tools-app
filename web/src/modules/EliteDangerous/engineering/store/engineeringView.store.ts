import { defineStore } from 'pinia'
import { computed, ref, watch } from 'vue'
import type { ShoppingFilter } from '../types/engineering.types'
import { CRAFT_KINDS } from '../utils/engineeringLabels'

const OVERLAY_TRADES_KEY = 'elite.engineering.overlayTrades'
const OVERLAY_TO_FIND_KEY = 'elite.engineering.overlayToFind'
const EVERYTHING: ShoppingFilter = { shipId: null, buildId: null }

// Ce que l'utilisateur a ouvert et choisi dans l'ingénierie, gardé en passant d'une page à l'autre : aucune donnée de jeu.
export const useEngineeringViewStore = defineStore('eliteEngineeringView', () => {
  const view = ref<'ships' | 'crafts' | 'shopping' | 'engineers'>('ships')
  const shipSource = ref<'fleet' | 'builds' | 'game' | 'compare'>('fleet')
  const craftKind = ref(CRAFT_KINDS[0].kind)

  // Liste de courses : onglet choisi, commun à la page et à l'overlay, et où elle est affichée.
  const shoppingFilter = ref<ShoppingFilter>(EVERYTHING)
  const shoppingPageShown = ref(false)
  const shoppingOverlayShown = ref(false)
  // Échanges détaillés dans l'overlay : utiles devant le courtier, pas pendant le farm.
  const overlayTradesShown = ref(localStorage.getItem(OVERLAY_TRADES_KEY) !== 'false')
  watch(overlayTradesShown, value => localStorage.setItem(OVERLAY_TRADES_KEY, String(value)))
  // « Reste à trouver » de l'overlay, masquable à part.
  const overlayToFindShown = ref(localStorage.getItem(OVERLAY_TO_FIND_KEY) !== 'false')
  watch(overlayToFindShown, value => localStorage.setItem(OVERLAY_TO_FIND_KEY, String(value)))
  const shoppingShown = computed(() => shoppingPageShown.value || shoppingOverlayShown.value)
  const unfiltered = computed(() => shoppingFilter.value.shipId === null && shoppingFilter.value.buildId === null)

  function showEverything() {
    shoppingFilter.value = EVERYTHING
  }

  function clear() {
    view.value = 'ships'
    shipSource.value = 'fleet'
    craftKind.value = CRAFT_KINDS[0].kind
    shoppingPageShown.value = false
    shoppingOverlayShown.value = false
    showEverything()
  }

  return { view, shipSource, craftKind, shoppingFilter, shoppingPageShown, shoppingOverlayShown, overlayTradesShown, overlayToFindShown, shoppingShown, unfiltered, showEverything, clear }
})
