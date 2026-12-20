import { computed, effectScope, ref, watch } from 'vue'
import { useItineraryStore } from '../store/itinerary.store'
import type { OverlayState } from '@/modules/Core/Overlay/types/overlay.types'
import { closeOverlay, openOverlay, subscribeOverlay, updateOverlay } from '@/modules/Core/Overlay/services/overlay.service'
import type { ItineraryOverlayToggleBody } from './itineraryOverlay.types'
import { onPicoThemeLoaded, readPicoAccent } from '@/ui/picoTheme'

// Relie le store à la fenêtre d'overlay (process séparé, sans accès aux stores) : montre l'itinéraire affiché, renvoie les clics.
// Ouvrir ou fermer l'overlay ne change jamais le suivi de la route.

const OVERLAY_ID = 'elite-itinerary'
let started = false

// Démarré une seule fois, hors du composant appelant : l'overlay reste à jour en changeant de page.
export function startItineraryOverlay(): void {
  if (started) return
  started = true
  effectScope(true).run(connectOverlay)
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
      borderColor: accent.value.background,
      titleColor: accent.value.text,
      props: { ...itinerary.displayedTracking },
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
    onClosed() {
      // Fermé par Tools lui-même : déjà pris en compte.
      if (!isOpen) return
      isOpen = false
      itinerary.hideItinerary()
    },
  })
}
