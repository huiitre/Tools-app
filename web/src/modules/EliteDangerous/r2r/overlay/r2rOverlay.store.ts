import { defineStore } from 'pinia'
import { computed, ref, watch } from 'vue'
import { useR2rStore } from '../store/r2r.store'
import { routeSystems } from '../utils/r2rRoute'
import type { R2rExpeditionDetail } from '../types/r2r.types'
import type { OverlayState } from '@/modules/Core/Overlay/types/overlay.types'
import { closeOverlay, openOverlay, subscribeOverlay, updateOverlay } from '@/modules/Core/Overlay/services/overlay.service'
import type { R2rOverlayCompleteSystem, R2rOverlayProps, R2rOverlayToggleBody } from './r2rOverlay.types'

// Un seul overlay Road to Riches à la fois : ouvrir une autre expédition remplace son contenu.
const OVERLAY_ID = 'elite-r2r'
const OVERLAY_COLOR = '#c87820'

// Le nom d'une planète commence par celui de son système : seul le suffixe sert dans l'overlay.
function bodyLabel(systemName: string, bodyName: string): string {
  return bodyName.startsWith(systemName) ? bodyName.slice(systemName.length).trim() || bodyName : bodyName
}

function buildProps(expedition: R2rExpeditionDetail): R2rOverlayProps {
  const systems = routeSystems(expedition)
  const systemIndex = expedition.currentSystemIndex
  const system = systems[systemIndex]
  return {
    systemIndex,
    systemCount: systems.length,
    system: system
      ? {
          name: system.name,
          jumps: system.jumps,
          bodies: system.bodies.map(b => ({
            id64: b.id64,
            label: bodyLabel(system.name, b.name),
            subtype: b.subtype,
            distance: b.distance_to_arrival,
            done: expedition.currentBodiesDone.includes(b.id64),
          })),
        }
      : null,
  }
}

export const useR2rOverlayStore = defineStore('r2rOverlay', () => {
  const r2r = useR2rStore()
  const isOpen = ref(false)

  const state = computed<OverlayState | null>(() => {
    const expedition = r2r.overlayExpedition
    if (!expedition) return null
    return {
      component: 'elite-r2r',
      title: `◈ ${expedition.name}`,
      closable: true,
      lockable: true,
      borderColor: OVERLAY_COLOR,
      props: { ...buildProps(expedition) },
    }
  })

  function isShowing(expeditionId: string): boolean {
    return r2r.overlayExpedition?.id === expeditionId
  }

  function toggle(expedition: R2rExpeditionDetail) {
    r2r.showInOverlay(isShowing(expedition.id) ? null : expedition)
  }

  // La fenêtre suit l'expédition affichée : ouverte, mise à jour ou fermée.
  watch(state, async (next) => {
    if (!next) {
      if (isOpen.value) await closeOverlay(OVERLAY_ID)
      isOpen.value = false
      return
    }
    if (isOpen.value) {
      await updateOverlay(OVERLAY_ID, next)
      return
    }
    isOpen.value = true
    await openOverlay({ id: OVERLAY_ID, ...next })
  })

  subscribeOverlay(OVERLAY_ID, {
    onEvent(name, payload) {
      const expedition = r2r.overlayExpedition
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
      isOpen.value = false
      r2r.showInOverlay(null)
    },
  })

  return { isShowing, toggle }
})
