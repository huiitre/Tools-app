import { computed, effectScope, ref, watch } from 'vue'
import { useR2rStore } from '../store/r2r.store'
import type { R2rExpeditionDetail } from '../types/r2r.types'
import type { OverlayState } from '@/modules/Core/Overlay/types/overlay.types'
import { closeOverlay, openOverlay, subscribeOverlay, updateOverlay } from '@/modules/Core/Overlay/services/overlay.service'
import type { R2rOverlayToggleBody } from './r2rOverlay.types'

// Relie le store à la fenêtre d'overlay (process séparé, sans accès aux stores) : transmet le suivi, renvoie les clics.

const OVERLAY_ID = 'elite-r2r'
const OVERLAY_COLOR = '#c87820'

const requested = ref(false)
let started = false

// Démarré une seule fois, hors du composant appelant : l'overlay reste à jour en changeant de page.
export function startR2rOverlay(): void {
  if (started) return
  started = true
  effectScope(true).run(connectOverlay)
}

export function isR2rOverlayOpen(): boolean {
  return requested.value
}

export function isR2rOverlayShowing(expeditionId: string): boolean {
  return requested.value && useR2rStore().isTracked(expeditionId)
}

// L'overlay montre l'expédition suivie : l'ouvrir sur une autre la fait suivre à sa place.
export function showR2rOverlay(expedition: R2rExpeditionDetail): void {
  const r2r = useR2rStore()
  if (!r2r.isTracked(expedition.id)) r2r.trackExpedition(expedition)
  requested.value = true
}

// Fermer l'overlay arrête aussi le suivi ; le rouvrir le reprend.
export function hideR2rOverlay(): void {
  useR2rStore().stopTracking()
}

function connectOverlay(): void {
  const r2r = useR2rStore()
  let isOpen = false

  const state = computed<OverlayState | null>(() => {
    if (!requested.value || !r2r.trackedExpedition || !r2r.tracking) return null
    return {
      component: 'elite-r2r',
      title: `◈ ${r2r.trackedExpedition.name}`,
      closable: true,
      lockable: true,
      borderColor: OVERLAY_COLOR,
      props: { ...r2r.tracking },
    }
  })

  watch(state, async (next) => {
    if (!next) {
      // Suivi arrêté : l'overlay ne doit pas revenir tout seul au prochain suivi.
      requested.value = false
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
      if (name !== 'toggle-body' || !r2r.trackedExpedition) return
      const event = payload as R2rOverlayToggleBody
      r2r.checkBody(r2r.trackedExpedition, event.stepIndex, event.bodyId, event.checked)
    },
    onClosed(byUser) {
      // Fermé par Tools lui-même : déjà pris en compte.
      if (!isOpen) return
      isOpen = false
      requested.value = false
      // Quitter Tools ferme aussi l'overlay, sans arrêter le suivi.
      if (byUser) r2r.stopTracking()
    },
  })
}
