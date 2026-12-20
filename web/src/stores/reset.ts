import { useAlmanaxStore } from "@/modules/Dofus/almanax/almanax.store";
import { useCatalogueStore } from "@/modules/Dofus/catalogue/catalogue.store";
import { useDofusStore } from "@/modules/Dofus/dofus.store"
import { useDofusConfigStore } from "@/modules/Dofus/preferences/preferences.store";
import { useRiotStore } from "@/modules/Riot/riot.store";
import { useGameServersStore } from "@/modules/Core/GameServers/store/gameServers.store";
import { useTodolistStore } from "@/modules/Todolist/todolist.store";
import { useItineraryStore } from "@/modules/EliteDangerous/itinerary/store/itinerary.store";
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
  // La route suivie et celle de l'overlay appartiennent au compte qui se déconnecte.
  const itinerary = useItineraryStore();
  itinerary.stopTracking();
  itinerary.hideItinerary();

  // unsubscribeLive() avant $reset() : l'abonnement au hub vit hors du state Pinia, $reset()
  // seul ne le couperait pas et en perdrait la référence.
  const gameServers = useGameServersStore();
  gameServers.unsubscribeLive();
  gameServers.$reset();
}