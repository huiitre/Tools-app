import type { AiTool } from '@/modules/Core/AiTools/aiTools.types'
import { findByName, matchByName } from '@/modules/Core/AiTools/aiToolNames'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { useItineraryStore } from '@/modules/EliteDangerous/itinerary/store/itinerary.store'
import type { ItineraryDetail, ItinerarySummary, ItinerarySystem } from '@/modules/EliteDangerous/itinerary/types/itinerary.types'
import { trackingFrom } from '@/modules/EliteDangerous/itinerary/utils/itineraryProgress'
import { bodyShortName, routeSystems } from '@/modules/EliteDangerous/itinerary/utils/itineraryRoute'

const ROUTE_NAME = { type: 'string', minLength: 1, maxLength: 200, description: "Nom de l'itinéraire, ou son id donné par elite_routes." }

export async function findRoute(query: string): Promise<ItinerarySummary> {
  const store = useItineraryStore()
  await store.fetchItineraries()
  return findByName(store.itineraries, query, 'Itinéraire', route => [route.name, route.id])
}

function stepView(system: ItinerarySystem) {
  return {
    system: system.name,
    jumps: system.jumps,
    distanceLy: system.distance,
    planets: system.bodies.length > 0 ? system.bodies.map(body => `${bodyShortName(system.name, body.name)}${body.subtype ? ` (${body.subtype})` : ''}`) : undefined,
    travel: system.travel,
    trade: system.trade,
    engineer: system.engineer,
  }
}

function routeView(route: ItineraryDetail, count: number) {
  const systems = routeSystems(route)
  const here = useNavigationStore().currentSystem
  const tracking = trackingFrom(systems, route.currentSystemIndex, route.currentBodiesDone, here, useItineraryStore().isTracked(route.id))
  const next = systems.slice(route.currentSystemIndex + 1, route.currentSystemIndex + 1 + count)
  return {
    name: route.name,
    type: route.type,
    followed: tracking.active,
    commanderSystem: here?.name ?? 'inconnu',
    finished: tracking.current === null,
    step: Math.min(route.currentSystemIndex + 1, systems.length),
    stepCount: systems.length,
    // location : le commandant est-il sur l'étape en cours ?
    current: tracking.current && {
      ...tracking.current,
      bodies: tracking.current.bodies.map(body => ({ name: body.name, subtype: body.subtype, distanceLs: body.distance, done: body.done })),
    },
    next: next.map(stepView),
  }
}

export const ITINERARY_AI_TOOLS: AiTool[] = [
  {
    name: 'elite_routes',
    title: 'Mes itinéraires',
    description: 'Itinéraires enregistrés dans Tools, du plus récent au plus ancien, avec leur avancement. Pour les prochains systèmes : elite_current_route.',
    readOnly: true,
    inputSchema: {
      type: 'object',
      properties: {
        name: { type: 'string', minLength: 1, description: 'Limiter aux itinéraires dont le nom contient ces mots.' },
        count: { type: 'integer', minimum: 1, maximum: 100, description: "Nombre d'itinéraires au plus, 20 par défaut." },
      },
      additionalProperties: false,
    },
    run: async (args: { name?: string; count?: number }) => {
      const store = useItineraryStore()
      await store.fetchItineraries()
      const wanted = args.name ? matchByName(store.itineraries, args.name, route => [route.name]) : store.itineraries
      const recent = [...wanted].sort((a, b) => b.updatedAt.localeCompare(a.updatedAt))
      return {
        total: recent.length,
        routes: recent.slice(0, args.count ?? 20).map(route => ({
          id: route.id, name: route.name, type: route.type, followed: store.isTracked(route.id), stepsDone: route.currentSystemIndex,
          stepCount: route.totalSystems, updatedAt: route.updatedAt,
        })),
      }
    },
  },
  {
    name: 'elite_current_route',
    title: 'Itinéraire en cours',
    description: "Itinéraire suivi en ce moment dans Elite Dangerous : étape en cours, planètes faites ou à faire, et prochains systèmes dans l'ordre. Avec route : même chose pour un autre itinéraire.",
    readOnly: true,
    inputSchema: {
      type: 'object',
      properties: {
        count: { type: 'integer', minimum: 1, maximum: 50, description: 'Nombre de prochains systèmes, 10 par défaut.' },
        route: ROUTE_NAME,
      },
      additionalProperties: false,
    },
    run: async (args: { count?: number; route?: string }) => {
      const store = useItineraryStore()
      const route = args.route ? await store.readItinerary((await findRoute(args.route)).id) : store.trackedItinerary ?? store.displayedItinerary
      if (!route) throw new Error("Aucun itinéraire suivi. elite_routes donne la liste, elite_follow_route en démarre un.")
      return routeView(route, args.count ?? 10)
    },
  },
  {
    name: 'elite_follow_route',
    title: 'Suivre un itinéraire',
    description: "Démarre ou reprend le suivi d'un itinéraire (il avance alors avec les sauts en jeu), ou met en pause celui qui est suivi. Un seul itinéraire est suivi à la fois.",
    readOnly: false,
    inputSchema: {
      type: 'object',
      properties: {
        action: { type: 'string', enum: ['follow', 'pause'], description: "follow : suivre l'itinéraire donné. pause : arrêter le suivi en cours." },
        route: ROUTE_NAME,
      },
      required: ['action'],
      additionalProperties: false,
    },
    run: async (args: { action: 'follow' | 'pause'; route?: string }) => {
      const store = useItineraryStore()
      if (args.action === 'pause') {
        const followed = store.trackedItinerary
        if (!followed) throw new Error('Aucun itinéraire suivi.')
        store.stopTracking()
        return { done: 'Suivi en pause', route: followed.name }
      }
      if (!args.route) throw new Error("Indique l'itinéraire à suivre.")
      const route = await store.readItinerary((await findRoute(args.route)).id)
      store.trackItinerary(route)
      return { done: 'Itinéraire suivi', route: routeView(route, 3) }
    },
  },
  {
    name: 'elite_rename_route',
    title: 'Renommer un itinéraire',
    description: "Change le nom d'un itinéraire.",
    readOnly: false,
    inputSchema: {
      type: 'object',
      properties: { route: ROUTE_NAME, newName: { type: 'string', minLength: 1, maxLength: 100, description: 'Nouveau nom.' } },
      required: ['route', 'newName'],
      additionalProperties: false,
    },
    run: async (args: { route: string; newName: string }) => {
      const name = args.newName.trim()
      if (!name) throw new Error('Donne un nom.')
      const route = await findRoute(args.route)
      const before = route.name
      await useItineraryStore().renameItinerary(route.id, name)
      return { done: 'Itinéraire renommé', before, after: name }
    },
  },
]
