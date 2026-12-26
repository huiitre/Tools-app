import type { AiTool } from '@/modules/Core/AiTools/aiTools.types'
import { useItineraryStore } from '@/modules/EliteDangerous/itinerary/store/itinerary.store'
import { useTravelPlannerStore } from '@/modules/EliteDangerous/search/travel/travelPlanner.store'
import type { TravelSummary } from '@/modules/EliteDangerous/search/types/search.types'
import { useShipStore } from '@/modules/EliteDangerous/ship/store/ship.store'
import { waitFor } from './waitFor'

let running: Promise<TravelSummary> | null = null

export const TRAVEL_AI_TOOLS: AiTool[] = [
  {
    name: 'elite_plan_travel',
    title: 'Calculer un trajet',
    description: "Calcule un trajet saut par saut vers un système, avec le vaisseau piloté : nombre de sauts, d'étoiles à neutrons et de pleins. N'enregistre rien (ensuite : elite_create_travel_route). Peut durer : si finished est faux, rappelle l'outil sans destination pour la suite.",
    readOnly: true,
    inputSchema: {
      type: 'object',
      properties: {
        destination: { type: 'string', minLength: 1, maxLength: 100, description: "Système d'arrivée. Absent : attendre le calcul en cours." },
        origin: { type: 'string', maxLength: 100, description: 'Système de départ. Absent : position du commandant.' },
        useNeutrons: { type: 'boolean', description: 'Passer par les étoiles à neutrons. Absent : réglage de la page.' },
        refuelEverywhere: { type: 'boolean', description: 'Faire le plein à chaque étoile écopable du trajet. Absent : réglage de la page.' },
      },
      additionalProperties: false,
    },
    run: async (args: { destination?: string; origin?: string; useNeutrons?: boolean; refuelEverywhere?: boolean }) => {
      const planner = useTravelPlannerStore()
      if (args.destination) {
        if (planner.planning) throw new Error("Un calcul est déjà en cours : rappelle l'outil sans destination pour l'attendre.")
        planner.origin = args.origin ?? null
        planner.arrival = args.destination
        if (args.useNeutrons !== undefined) planner.useNeutrons = args.useNeutrons
        if (args.refuelEverywhere !== undefined) planner.refuelEverywhere = args.refuelEverywhere
        running = planner.plan()
      }
      if (!running) throw new Error("Indique le système d'arrivée (destination).")
      const current = running
      try {
        if (!await waitFor(current)) return { finished: false }
      } catch (error) {
        running = null
        throw error
      }
      return { finished: true, ship: useShipStore().info?.type, ...await current }
    },
  },
  {
    name: 'elite_create_travel_route',
    title: "Créer l'itinéraire du trajet",
    description: "Crée l'itinéraire du dernier trajet calculé par elite_plan_travel ; Tools l'efface à l'arrivée. Pour le suivre ensuite : elite_follow_route ; pour le montrer : tools_show_page, page elite_itineraries.",
    readOnly: false,
    inputSchema: { type: 'object', properties: {}, additionalProperties: false },
    run: async () => {
      const travel = useTravelPlannerStore().planned
      const { id } = await useTravelPlannerStore().createItinerary()
      await useItineraryStore().fetchItineraries()
      return { done: 'Itinéraire créé', id, name: `Vers ${travel?.destination}`, jumps: travel?.jumps }
    },
  },
]
