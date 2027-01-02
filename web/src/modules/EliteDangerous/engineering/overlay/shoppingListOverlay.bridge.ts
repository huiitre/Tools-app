import { gameTextsOf } from '@/modules/EliteDangerous/gameTexts/gameText'
import { computed, effectScope, watch } from 'vue'
import type { OverlayState } from '@/modules/Core/Overlay/types/overlay.types'
import { closeOverlay, openOverlay, subscribeOverlay, updateOverlay } from '@/modules/Core/Overlay/services/overlay.service'
import { forgetOverlay, rememberOverlay, rememberedOverlay } from '@/modules/Core/Overlay/utils/overlayMemory'
import { useMaterialTradersStore } from '../store/materialTraders.store'
import { useEngineeringViewStore } from '../store/engineeringView.store'
import { useShoppingListStore } from '../store/shoppingList.store'
import type { ShoppingFilter } from '../types/engineering.types'
import { shoppingOverlayContent } from '../utils/shoppingOverlay'

// Relie la liste de courses à la fenêtre d'overlay (process séparé, sans accès aux stores).

const OVERLAY_ID = 'elite-shopping-list'
// Overlay principal, auquel celui-ci peut se coller.
const CURRENT_SYSTEM_OVERLAY_ID = 'elite-current-system'
let started = false

export function toggleShoppingListOverlay(): void {
  startShoppingListOverlay()
  const view = useEngineeringViewStore()
  view.shoppingOverlayShown = !view.shoppingOverlayShown
}

// Rouvert, sur le même onglet, s'il était affiché à la fermeture de Tools ou avant un rafraîchissement.
export function restoreShoppingListOverlay(): void {
  const remembered = rememberedOverlay(OVERLAY_ID)
  const view = useEngineeringViewStore()
  if (!remembered || view.shoppingOverlayShown) return
  startShoppingListOverlay()
  const { shipId, buildId } = JSON.parse(remembered) as ShoppingFilter
  view.shoppingFilter = { shipId, buildId }
  view.shoppingOverlayShown = true
}

// Démarré une seule fois, hors du composant appelant : l'overlay reste à jour en changeant de page.
function startShoppingListOverlay(): void {
  if (started) return
  started = true
  effectScope(true).run(connectOverlay)
}

function connectOverlay(): void {
  const view = useEngineeringViewStore()
  const shopping = useShoppingListStore()
  const traders = useMaterialTradersStore()
  let isOpen = false

  const state = computed<OverlayState | null>(() => {
    if (!view.shoppingOverlayShown) return null
    return {
      component: 'elite-shopping-list',
      title: ['Courses', shopping.filterLabel].filter(Boolean).join(' · '),
      closable: true,
      lockable: true,
      dockTo: CURRENT_SYSTEM_OVERLAY_ID,
      startsFree: true,
      props: { texts: gameTextsOf('trader_line'), content: shoppingOverlayContent(shopping.list, traders.traders), tradesShown: view.overlayTradesShown, toFindShown: view.overlayToFindShown },
    }
  })

  watch(state, async (next) => {
    if (!next) {
      if (!isOpen) return
      isOpen = false
      await closeOverlay(OVERLAY_ID)
      return
    }
    if (isOpen) {
      await updateOverlay(OVERLAY_ID, next)
      return
    }
    isOpen = true
    await openOverlay({ id: OVERLAY_ID, ...next })
  })

  watch([() => view.shoppingOverlayShown, () => view.shoppingFilter], ([shown, filter]) => {
    if (shown) rememberOverlay(OVERLAY_ID, JSON.stringify(filter))
    else forgetOverlay(OVERLAY_ID)
  }, { flush: 'sync' })

  subscribeOverlay(OVERLAY_ID, {
    onEvent(name, payload) {
      if (name === 'toggle-trades') view.overlayTradesShown = !view.overlayTradesShown
      if (name === 'toggle-to-find') view.overlayToFindShown = !view.overlayToFindShown
      if (name === 'next-trader') traders.showNext(String(payload))
    },
    onClosed(byUser) {
      // Fermé par Tools lui-même : déjà pris en compte.
      if (!isOpen) return
      isOpen = false
      const remembered = rememberedOverlay(OVERLAY_ID)
      view.shoppingOverlayShown = false
      // Fermé avec Tools : il reviendra au prochain lancement.
      if (remembered && !byUser) rememberOverlay(OVERLAY_ID, remembered)
    },
  })
}
