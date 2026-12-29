import { computed, effectScope } from 'vue'
import { storeToRefs } from 'pinia'
import { bindOverlayWindow } from '@/modules/Core/Overlay/services/overlayWindow'
import type { OverlayState } from '@/modules/Core/Overlay/types/overlay.types'
import { rememberedOverlay } from '@/modules/Core/Overlay/utils/overlayMemory'
import { useMissionFilterStore } from '../store/missionFilter.store'
import { useMissionsStore } from '../store/missions.store'

// Relie les missions cochées à la fenêtre d'overlay (process séparé, sans accès aux stores).

const OVERLAY_ID = 'elite-missions'
// Overlay principal, auquel celui-ci peut se coller.
const CURRENT_SYSTEM_OVERLAY_ID = 'elite-current-system'
let started = false

export function toggleMissionsOverlay(): void {
  startMissionsOverlay()
  const filter = useMissionFilterStore()
  filter.overlayShown = !filter.overlayShown
}

// Rouvert s'il était affiché à la fermeture de Tools ou avant un rafraîchissement.
export function restoreMissionsOverlay(): void {
  if (!rememberedOverlay(OVERLAY_ID)) return
  startMissionsOverlay()
  useMissionFilterStore().overlayShown = true
}

// Démarré une seule fois, hors du composant appelant : l'overlay reste à jour en changeant de page.
function startMissionsOverlay(): void {
  if (started) return
  started = true
  effectScope(true).run(connectOverlay)
}

function connectOverlay(): void {
  const filter = useMissionFilterStore()
  const missions = useMissionsStore()
  const { overlayShown } = storeToRefs(filter)
  // Aucune mission cochée : la fenêtre disparaît, et revient avec la prochaine.
  const state = computed<OverlayState | null>(() => {
    if (!filter.overlayShown || filter.overlayMissions.length === 0) return null
    return {
      component: 'elite-missions',
      closable: true,
      lockable: true,
      dockTo: CURRENT_SYSTEM_OVERLAY_ID,
      startsFree: true,
      props: { missions: filter.overlayMissions, progress: missions.progress },
    }
  })
  bindOverlayWindow(OVERLAY_ID, overlayShown, state)
}
