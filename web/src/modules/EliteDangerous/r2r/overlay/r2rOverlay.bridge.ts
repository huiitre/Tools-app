import { computed, effectScope, watch } from 'vue'
import { useR2rStore } from '../store/r2r.store'
import type { OverlayState } from '@/modules/Core/Overlay/types/overlay.types'
import { closeOverlay, openOverlay, subscribeOverlay, updateOverlay } from '@/modules/Core/Overlay/services/overlay.service'
import type { R2rOverlayToggleBody } from './r2rOverlay.types'

// Relie le store à la fenêtre d'overlay (process séparé, sans accès aux stores) : montre l'expédition affichée, renvoie les clics.
// Ouvrir ou fermer l'overlay ne change jamais le suivi de la route.

const OVERLAY_ID = 'elite-r2r'
const OVERLAY_COLOR = '#c87820'

let started = false

// Démarré une seule fois, hors du composant appelant : l'overlay reste à jour en changeant de page.
export function startR2rOverlay(): void {
  if (started) return
  started = true
  effectScope(true).run(connectOverlay)
}

function connectOverlay(): void {
  const r2r = useR2rStore()
  let isOpen = false

  const state = computed<OverlayState | null>(() => {
    if (!r2r.displayedExpedition || !r2r.displayedTracking) return null
    return {
      component: 'elite-r2r',
      title: `◈ ${r2r.displayedExpedition.name}`,
      closable: true,
      lockable: true,
      borderColor: OVERLAY_COLOR,
      props: { ...r2r.displayedTracking },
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
      if (name !== 'toggle-body' || !r2r.displayedExpedition) return
      const event = payload as R2rOverlayToggleBody
      r2r.checkBody(r2r.displayedExpedition, event.stepIndex, event.bodyId, event.checked)
    },
    onClosed() {
      // Fermé par Tools lui-même : déjà pris en compte.
      if (!isOpen) return
      isOpen = false
      r2r.hideExpedition()
    },
  })
}
