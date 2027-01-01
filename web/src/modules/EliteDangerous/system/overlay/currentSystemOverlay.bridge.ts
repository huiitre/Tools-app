import { computed, effectScope, ref, watch } from 'vue'
import type { OverlayState } from '@/modules/Core/Overlay/types/overlay.types'
import { closeOverlay, openOverlay, subscribeOverlay, updateOverlay } from '@/modules/Core/Overlay/services/overlay.service'
import { forgetOverlay, rememberOverlay, rememberedOverlay } from '@/modules/Core/Overlay/utils/overlayMemory'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { useShipStore } from '@/modules/EliteDangerous/ship/store/ship.store'
import { useSamplingStore } from '@/modules/EliteDangerous/exobiology/store/sampling.store'
import { gameTextsOf } from '@/modules/EliteDangerous/gameTexts/gameText'
import { compassSeries } from '@/modules/EliteDangerous/exobiology/utils/sampling'
import { useUnsoldSamplesStore } from '@/modules/EliteDangerous/exobiology/store/unsold.store'
import { unsoldReminder, unsoldTotal } from '@/modules/EliteDangerous/exobiology/utils/unsoldSamples'
import { useExplorationStore } from '@/modules/EliteDangerous/exploration/store/exploration.store'
import { useEliteJournalStore } from '@/modules/EliteDangerous/journal/journal.store'
import { useCurrentSystemStore } from '@/modules/EliteDangerous/system/store/currentSystem.store'
import { systemExobiology } from '@/modules/EliteDangerous/exobiology/utils/bodyExobiology'
import { useBodyFilterStore } from '@/modules/EliteDangerous/system/store/bodyFilter.store'
import { useFleetCarrierStore } from '@/modules/EliteDangerous/fleetCarrier/store/fleetCarrier.store'
import { nextCarrierStep } from '@/modules/EliteDangerous/fleetCarrier/utils/carrierRoute'
import type { CarrierOverlayState } from '@/modules/EliteDangerous/fleetCarrier/types/fleetCarrier.types'
import { visibleBodyIds } from '@/modules/EliteDangerous/system/utils/bodyFilter'

// Relie les stores du jeu à la fenêtre d'overlay (process séparé, sans accès aux stores).

const OVERLAY_ID = 'elite-current-system'

// Affiché ou non : demandé depuis la page, gardé en changeant de page.
export const currentSystemOverlayShown = ref(false)

let started = false

export function toggleCurrentSystemOverlay(): void {
  currentSystemOverlayShown.value = !currentSystemOverlayShown.value
  if (currentSystemOverlayShown.value) rememberOverlay(OVERLAY_ID, 'true')
  else forgetOverlay(OVERLAY_ID)
}

// Rouvert s'il était affiché à la fermeture de Tools ou avant un rafraîchissement.
export function restoreCurrentSystemOverlay(): void {
  if (!rememberedOverlay(OVERLAY_ID)) return
  startCurrentSystemOverlay()
  currentSystemOverlayShown.value = true
}

// Démarré une seule fois, hors du composant appelant : l'overlay reste à jour en changeant de page.
export function startCurrentSystemOverlay(): void {
  if (started) return
  started = true
  effectScope(true).run(connectOverlay)
}

function connectOverlay(): void {
  const navigation = useNavigationStore()
  const ship = useShipStore()
  const current = useCurrentSystemStore()
  const sampling = useSamplingStore()
  const unsold = useUnsoldSamplesStore()
  const exploration = useExplorationStore()
  const journal = useEliteJournalStore()
  const fleetCarrier = useFleetCarrierStore()
  // Le journal peut ne plus parler du carrier : l'état déjà enregistré suffit.
  fleetCarrier.load().catch(e => console.warn('[EliteFleetCarrier] Chargement impossible', e))
  let isOpen = false

  const bodyFilter = useBodyFilterStore()
  // Même filtre que la page : l'overlay ne reçoit que les astres retenus.
  const exobiology = computed(() => systemExobiology(current.system, bodyFilter.excludedSpecies))
  const shownBodyIds = computed(() => visibleBodyIds(current.system, exobiology.value, bodyFilter.categories))

  const carrier = computed<CarrierOverlayState | null>(() => {
    const current = fleetCarrier.carrier
    if (!current) return null
    return {
      jump: current.jump,
      position: current.position,
      fuel: current.fuel,
      next: nextCarrierStep(current.route),
      stepNumber: current.route && current.route.currentIndex >= 0 ? current.route.currentIndex : null,
      stepCount: current.route ? current.route.steps.length - 1 : 0,
    }
  })

  const state = computed<OverlayState | null>(() => {
    if (!currentSystemOverlayShown.value) return null
    // Sans titre ni bordure (choix de l'utilisateur) : seuls la croix et le cadenas restent.
    return {
      component: 'elite-current-system',
      closable: true,
      lockable: true,
      props: {
        texts: gameTextsOf('planet'),
        nextJump: navigation.nextJump,
        fuel: ship.fuel,
        system: current.system,
        shownBodyIds: shownBodyIds.value,
        exobiology: exobiology.value,
        jumping: navigation.jumpStartedAt !== null,
        sampling: compassSeries(sampling.series, navigation.nearbyBody?.bodyId ?? null, current.system?.id64 ?? null),
        position: sampling.position,
        nearbyBodyId: navigation.nearbyBody?.bodyId ?? null,
        unsold: unsoldReminder(navigation.dockedStation, unsold.samples),
        gameRunning: journal.gameRunning,
        carrier: carrier.value,
        atStake: {
          samplesTotal: unsoldTotal(unsold.samples),
          samplesCount: unsold.samples.length,
          discoveriesTotal: exploration.unsold.total,
          discoveriesSystems: exploration.unsold.systems,
        },
      },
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
  }, { deep: true })

  subscribeOverlay(OVERLAY_ID, {
    onEvent() {},
    onClosed(byUser) {
      // Fermé avec Tools : il reviendra au prochain lancement.
      if (byUser) forgetOverlay(OVERLAY_ID)
      // Fermé par Tools lui-même : déjà pris en compte.
      if (!isOpen) return
      isOpen = false
      currentSystemOverlayShown.value = false
    },
  })
}
