import { useAlmanaxStore } from "@/modules/Dofus/almanax/almanax.store";
import { useCatalogueStore } from "@/modules/Dofus/catalogue/catalogue.store";
import { useDofusStore } from "@/modules/Dofus/dofus.store"
import { useDofusConfigStore } from "@/modules/Dofus/preferences/preferences.store";
import { useRiotStore } from "@/modules/Riot/riot.store";
import { useGameServersStore } from "@/modules/Core/GameServers/store/gameServers.store";
import { useTodolistStore } from "@/modules/Todolist/todolist.store";
import { useItineraryStore } from "@/modules/EliteDangerous/itinerary/store/itinerary.store";
import { useCommanderSyncStore } from "@/modules/EliteDangerous/commander/store/commanderSync.store";
import { useEngineeringPlanStore } from "@/modules/EliteDangerous/engineering/store/engineeringPlan.store";
import { useEngineeringViewStore } from "@/modules/EliteDangerous/engineering/store/engineeringView.store";
import { useShipBuildsStore } from "@/modules/EliteDangerous/engineering/store/shipBuilds.store";
import { useShipComparisonStore } from "@/modules/EliteDangerous/engineering/store/shipComparison.store";
import { useShoppingListStore } from "@/modules/EliteDangerous/engineering/store/shoppingList.store";
import { useMealsStore } from "@/modules/Health/meals/store/meals.store";
import { useWeightLogsStore } from "@/modules/Health/weightLogs/store/weightLogs.store";
import { useBourseStore } from "@/modules/Bourse/store/bourse.store";

export const resetSessionStores = () => {

  useDofusStore().$reset();
  useDofusConfigStore().$reset();
  useCatalogueStore().$reset();
  useAlmanaxStore().$reset();
  useRiotStore().clearAll();
  // Données personnelles : le compte suivant ne doit jamais voir les listes du précédent.
  useTodolistStore().$reset();
  useBourseStore().clearAll();
  useWeightLogsStore().$reset();
  useMealsStore().$reset();
  // La route suivie et celle de l'overlay appartiennent au compte qui se déconnecte.
  const itinerary = useItineraryStore();
  itinerary.stopTracking();
  itinerary.hideItinerary();
  // Commandant, vaisseaux, wishlist et projets aussi. L'affichage d'abord : la liste de courses n'est plus relue.
  useEngineeringViewStore().clear();
  useCommanderSyncStore().clear();
  useEngineeringPlanStore().clear();
  useShipBuildsStore().clear();
  useShipComparisonStore().clear();
  useShoppingListStore().clear();

  // unsubscribeLive() avant $reset() : l'abonnement au hub vit hors du state Pinia, $reset()
  // seul ne le couperait pas et en perdrait la référence.
  const gameServers = useGameServersStore();
  gameServers.unsubscribeLive();
  gameServers.$reset();
}