import { computed, watch } from 'vue'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { RoleCode } from '@/modules/Auth/types/auth.types'
import { useEliteJournalStore } from './journal.store'
import { subscribeJournal } from './journal.dispatcher'
import { connectNavigationToJournal } from '@/modules/EliteDangerous/navigation/journal/navigation.journal'
import { connectShipToJournal } from '@/modules/EliteDangerous/ship/journal/ship.journal'
import { connectCurrentSystemToJournal } from '@/modules/EliteDangerous/system/journal/currentSystem.journal'
import { connectSamplingToJournal } from '@/modules/EliteDangerous/exobiology/journal/sampling.journal'
import { connectExplorationToJournal } from '@/modules/EliteDangerous/exploration/journal/exploration.journal'
import { connectCommanderToJournal } from '@/modules/EliteDangerous/commander/journal/commander.journal'
import { connectInventoryToJournal } from '@/modules/EliteDangerous/commander/journal/inventory.journal'
import { connectEngineersToJournal } from '@/modules/EliteDangerous/commander/journal/engineers.journal'
import { connectFleetCarrierToJournal } from '@/modules/EliteDangerous/fleetCarrier/journal/fleetCarrier.journal'
import { connectFrenchNamesToJournal } from '@/modules/EliteDangerous/frenchNames/journal/frenchNames.journal'
import { connectVisitsToJournal } from '@/modules/EliteDangerous/search/journal/visits.journal'
import { connectMaterialTradersToJournal } from '@/modules/EliteDangerous/engineering/journal/materialTraders.journal'
import { connectMissionsToJournal } from '@/modules/EliteDangerous/missions/journal/missions.journal'
import { connectPowerplayToJournal } from '@/modules/EliteDangerous/powerplay/journal/powerplay.journal'
import { useGameItemsStore } from '@/modules/EliteDangerous/shared/store/gameItems.store'
import { restoreCurrentSystemOverlay } from '@/modules/EliteDangerous/system/overlay/currentSystemOverlay.bridge'
import { restoreShoppingListOverlay } from '@/modules/EliteDangerous/engineering/overlay/shoppingListOverlay.bridge'
import { restoreMissionsOverlay } from '@/modules/EliteDangerous/missions/overlay/missionsOverlay.bridge'
import { restoreItineraryOverlay } from '@/modules/EliteDangerous/itinerary/overlay/itineraryOverlay.bridge'

// Le journal est lu quelle que soit la page ouverte, tant que le compte connecté a le module Elite.
export function useEliteBackgroundSession() {
  if (!window.electron) return

  const auth = useAuthStore()
  const journal = useEliteJournalStore()
  const catalogue = useGameItemsStore()
  const allowed = computed(() => !!auth.user && auth.hasModuleAccess('elite_dangerous', RoleCode.READ_ONLY))

  // Chaque domaine Elite branche ici son adaptateur ; le commandant d'abord, les autres le lisent.
  connectCommanderToJournal()
  connectInventoryToJournal()
  connectEngineersToJournal()
  connectNavigationToJournal()
  connectShipToJournal()
  connectCurrentSystemToJournal()
  connectSamplingToJournal()
  connectExplorationToJournal()
  connectFleetCarrierToJournal()
  connectMaterialTradersToJournal()
  connectFrenchNamesToJournal()
  connectVisitsToJournal()
  connectMissionsToJournal()
  connectPowerplayToJournal()
  // Abonné en dernier : les overlays se rouvrent avec toutes les données relues.
  subscribeJournal({
    onReset: () => undefined,
    handlers: {},
    onHistoryLoaded: () => {
      restoreCurrentSystemOverlay()
      restoreItineraryOverlay()
      restoreShoppingListOverlay()
      restoreMissionsOverlay()
    },
  })

  // Grades d'abord : sans eux, le stock relu dépasserait le maximum du jeu.
  async function startReading() {
    await catalogue.load()
    if (allowed.value) journal.start()
  }

  watch(allowed, (now, before) => {
    if (now) void startReading()
    else if (before) journal.stop()
  }, { immediate: true })
}
