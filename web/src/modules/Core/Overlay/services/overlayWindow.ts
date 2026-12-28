import { watch, type Ref } from 'vue'
import type { OverlayState } from '../types/overlay.types'
import { forgetOverlay, rememberOverlay } from '../utils/overlayMemory'
import { closeOverlay, openOverlay, subscribeOverlay, updateOverlay } from './overlay.service'

// Tient la fenêtre d'un overlay à jour : shown = demandé par l'utilisateur et retenu ; state null = rien à montrer pour l'instant.
export function bindOverlayWindow(id: string, shown: Ref<boolean>, state: Ref<OverlayState | null>): void {
  let isOpen = false

  watch(state, async (next) => {
    if (!next) {
      if (!isOpen) return
      isOpen = false
      await closeOverlay(id)
      return
    }
    if (isOpen) {
      await updateOverlay(id, next)
      return
    }
    isOpen = true
    await openOverlay({ id, ...next })
  }, { immediate: true })

  watch(shown, (value) => {
    if (value) rememberOverlay(id, 'true')
    else forgetOverlay(id)
  }, { flush: 'sync' })

  subscribeOverlay(id, {
    onEvent() {},
    onClosed(byUser) {
      // Fermé par Tools lui-même : déjà pris en compte.
      if (!isOpen) return
      isOpen = false
      shown.value = false
      // Fermé avec Tools : il reviendra au prochain lancement.
      if (!byUser) rememberOverlay(id, 'true')
    },
  })
}
