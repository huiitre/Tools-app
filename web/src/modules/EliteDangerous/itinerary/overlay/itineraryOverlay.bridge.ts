import { computed, effectScope, ref, watch } from 'vue'
import { useItineraryStore } from '../store/itinerary.store'
import type { OverlayState } from '@/modules/Core/Overlay/types/overlay.types'
import { closeOverlay, openOverlay, subscribeOverlay, updateOverlay } from '@/modules/Core/Overlay/services/overlay.service'
import { forgetOverlay, rememberOverlay, rememberedOverlay } from '@/modules/Core/Overlay/utils/overlayMemory'
import type { ItineraryOverlayToggleBody } from './itineraryOverlay.types'
import { onPicoThemeLoaded, readPicoAccent } from '@/ui/picoTheme'

// Relie le store à la fenêtre d'overlay (process séparé, sans accès aux stores) : montre l'itinéraire affiché, renvoie les clics.
// Ouvrir ou fermer l'overlay ne change jamais le suivi de la route.

const OVERLAY_ID = 'elite-itinerary'
// Overlay principal, auquel celui-ci se colle.
const CURRENT_SYSTEM_OVERLAY_ID = 'elite-current-system'
let started = false

// Démarré une seule fois, hors du composant appelant : l'overlay reste à jour en changeant de page.
export function startItineraryOverlay(): void {
  if (started) return
  started = true
  effectScope(true).run(connectOverlay)
}

// Rouvre l'itinéraire affiché à la fermeture de Tools ou avant un rafraîchissement, et reprend son suivi.
export async function restoreItineraryOverlay(): Promise<void> {
  const id = rememberedOverlay(OVERLAY_ID)
  const itinerary = useItineraryStore()
  if (!id || itinerary.displayedItinerary) return
  startItineraryOverlay()
  try {
    const detail = await itinerary.readItinerary(id)
    // Un autre a pu être ouvert, ou celui-ci fermé, pendant le chargement.
    if (itinerary.displayedItinerary || rememberedOverlay(OVERLAY_ID) !== id) return
    if (!itinerary.trackedItinerary) itinerary.trackUnlessPaused(detail)
    itinerary.displayItinerary(itinerary.isTracked(id) ? itinerary.trackedItinerary! : detail)
  } catch (e) {
    // Supprimé entre-temps, ou API injoignable : rien ne s'ouvre.
    console.warn("[EliteItinerary] Overlay de l'itinéraire non rouvert", e)
  }
}

function connectOverlay(): void {
  const itinerary = useItineraryStore()
  let isOpen = false
  const accent = ref(readPicoAccent())
  onPicoThemeLoaded(() => { accent.value = readPicoAccent() })

  const state = computed<OverlayState | null>(() => {
    if (!itinerary.displayedItinerary || !itinerary.displayedTracking) return null
    return {
      component: 'elite-itinerary',
      title: `◈ ${itinerary.displayedItinerary.name}`,
      closable: true,
      lockable: true,
      dockTo: CURRENT_SYSTEM_OVERLAY_ID,
      props: { ...itinerary.displayedTracking, accent: accent.value.background },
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

  watch(() => itinerary.displayedItinerary?.id, (id) => {
    if (id) rememberOverlay(OVERLAY_ID, id)
    else forgetOverlay(OVERLAY_ID)
  }, { flush: 'sync' })

  subscribeOverlay(OVERLAY_ID, {
    onEvent(name, payload) {
      if (!itinerary.displayedItinerary) return
      // Même effet que le bouton de suivi de la page d'itinéraire.
      if (name === 'toggle-tracking') {
        if (itinerary.isTracked(itinerary.displayedItinerary.id)) itinerary.stopTracking()
        else itinerary.trackItinerary(itinerary.displayedItinerary)
        return
      }
      if (name !== 'toggle-body') return
      const event = payload as ItineraryOverlayToggleBody
      itinerary.checkBody(itinerary.displayedItinerary, event.stepIndex, event.bodyId, event.checked)
    },
    onClosed(byUser) {
      // Fermé par Tools lui-même : déjà pris en compte.
      if (!isOpen) return
      isOpen = false
      const id = itinerary.displayedItinerary?.id
      itinerary.hideItinerary()
      // Fermé avec Tools : il reviendra au prochain lancement.
      if (id && !byUser) rememberOverlay(OVERLAY_ID, id)
    },
  })
}
