import { computed, effectScope, watch } from 'vue'
import { useR2rStore } from '../store/r2r.store'
import type { OverlayState } from '@/modules/Core/Overlay/types/overlay.types'
import { closeOverlay, openOverlay, subscribeOverlay, updateOverlay } from '@/modules/Core/Overlay/services/overlay.service'
import type { R2rOverlayCompleteSystem, R2rOverlayToggleBody } from './r2rOverlay.types'

// Relie le store à la fenêtre d'overlay (process séparé, sans accès aux stores) : transmet l'étape, renvoie les clics.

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
    if (!r2r.trackedExpedition || !r2r.trackedStep) return null
    return {
      component: 'elite-r2r',
      title: `◈ ${r2r.trackedExpedition.name}`,
      closable: true,
      lockable: true,
      borderColor: OVERLAY_COLOR,
      props: { ...r2r.trackedStep },
    }
  })

  // La fenêtre suit l'expédition suivie : ouverte, mise à jour ou fermée.
  watch(state, async (next) => {
    if (!next) {
      if (isOpen) await closeOverlay(OVERLAY_ID)
      isOpen = false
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
      const expedition = r2r.trackedExpedition
      if (!expedition) return
      if (name === 'toggle-body') {
        const event = payload as R2rOverlayToggleBody
        r2r.toggleBody(expedition, event.systemIndex, event.bodyId, event.checked)
      } else if (name === 'complete-system') {
        const event = payload as R2rOverlayCompleteSystem
        r2r.completeSystem(expedition, event.systemIndex)
      }
    },
    onClosed() {
      isOpen = false
      r2r.stopTracking()
    },
  })
}
