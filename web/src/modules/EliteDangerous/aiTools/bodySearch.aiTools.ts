import type { AiTool } from '@/modules/Core/AiTools/aiTools.types'
import { findByName } from '@/modules/Core/AiTools/aiToolNames'
import { useItineraryStore } from '@/modules/EliteDangerous/itinerary/store/itinerary.store'
import { useBodySearchStore } from '@/modules/EliteDangerous/search/store/bodySearch.store'
import { bodyKey, useVisitsStore } from '@/modules/EliteDangerous/search/store/visits.store'
import type { BodySearchCriteria, FoundSystem, ValueRange } from '@/modules/EliteDangerous/search/types/search.types'
import { ATMOSPHERES, atmosphereLabel, SUBTYPES, subtypeLabel, VOLCANISM_TYPES, volcanismLabel } from '@/modules/EliteDangerous/search/utils/bodyChoices'
import { emptyCriteria } from '@/modules/EliteDangerous/search/utils/bodySearchCriteria'
import { useShipStore } from '@/modules/EliteDangerous/ship/store/ship.store'

// Sous le délai du serveur MCP : une longue vérification rend la main et reprend à l'appel suivant.
const FOOTFALL_WAIT_MS = 90_000

const RANGE = {
  type: 'object',
  properties: { min: { type: 'number' }, max: { type: 'number' } },
  additionalProperties: false,
}
const NAMES = { type: 'array', items: { type: 'string' }, maxItems: 60 }

interface PartialRange {
  min?: number
  max?: number
}

interface SearchArguments {
  search?: string
  origin?: string
  destination?: string
  radius?: number
  subtypes?: string[]
  atmospheres?: string[]
  volcanismTypes?: string[]
  temperature?: PartialRange
  gravity?: PartialRange
  distanceToArrival?: PartialRange
  pressure?: PartialRange
  minBiologicalSignals?: number
  minMappingValue?: number
  updatedBefore?: string
  count?: number
}

function toRange(range: PartialRange | undefined, saved: ValueRange): ValueRange {
  return range ? { min: range.min ?? null, max: range.max ?? null } : saved
}

// Valeurs de Spansh, reconnues aussi par leur libellé français.
function toChoices(wanted: string[] | undefined, saved: string[], choices: string[], label: (value: string) => string, what: string): string[] {
  return wanted ? wanted.map(name => findByName(choices, name, what, choice => [choice, label(choice)])) : saved
}

function criteriaFrom(args: SearchArguments, saved: BodySearchCriteria): BodySearchCriteria {
  return {
    origin: args.origin ?? saved.origin,
    destination: args.destination ?? saved.destination,
    radius: args.radius ?? saved.radius,
    subtypes: toChoices(args.subtypes, saved.subtypes, SUBTYPES, subtypeLabel, "Type d'astre"),
    atmospheres: toChoices(args.atmospheres, saved.atmospheres, ATMOSPHERES, atmosphereLabel, 'Atmosphère'),
    volcanismTypes: toChoices(args.volcanismTypes, saved.volcanismTypes, VOLCANISM_TYPES, volcanismLabel, 'Volcanisme'),
    temperature: toRange(args.temperature, saved.temperature),
    gravity: toRange(args.gravity, saved.gravity),
    distanceToArrival: toRange(args.distanceToArrival, saved.distanceToArrival),
    pressure: toRange(args.pressure, saved.pressure),
    minBiologicalSignals: args.minBiologicalSignals ?? saved.minBiologicalSignals,
    minMappingValue: args.minMappingValue ?? saved.minMappingValue,
    updatedBefore: args.updatedBefore ?? saved.updatedBefore,
  }
}

function systemView(system: FoundSystem) {
  const store = useBodySearchStore()
  return {
    system: system.name,
    distanceLy: Math.round(system.distance * 10) / 10,
    alreadyVisited: useVisitsStore().hasVisited(system.id64),
    bodies: system.bodies.map(body => ({
      name: body.name,
      type: subtypeLabel(body.subtype),
      atmosphere: body.atmosphere ? atmosphereLabel(body.atmosphere) : null,
      gravityG: body.gravity,
      temperatureK: body.temperature,
      distanceLs: Math.round(body.distanceToArrival),
      biologicalSignals: body.biologicalSignals,
      mappingValue: body.mappingValue,
      kept: store.chosen.has(bodyKey(system.id64, body.bodyId)),
      // Absent : pas vérifié. Null : personne ne le sait.
      alreadyFootfalled: store.footfalls.get(bodyKey(system.id64, body.bodyId)),
    })),
  }
}

function requireResults(): FoundSystem[] {
  const systems = useBodySearchStore().result?.systems ?? []
  if (systems.length === 0) throw new Error('Aucun résultat : lance d\'abord elite_search_bodies.')
  return systems
}

// Rend faux si la vérification dure encore à la fin du délai ; elle continue alors en arrière-plan.
async function waitFor(check: Promise<unknown>): Promise<boolean> {
  let timer: ReturnType<typeof setTimeout> | undefined
  const timeout = new Promise<boolean>(resolve => { timer = setTimeout(() => resolve(false), FOOTFALL_WAIT_MS) })
  try {
    return await Promise.race([check.then(() => true), timeout])
  } finally {
    clearTimeout(timer)
  }
}

let footfallCheck: Promise<number | null> | null = null

export const BODY_SEARCH_AI_TOOLS: AiTool[] = [
  {
    name: 'elite_search_bodies',
    title: 'Chercher des corps célestes',
    description: "Cherche des planètes ou étoiles dans la galaxie (base Spansh), autour d'un système ou le long d'un trajet. Remplit la page Recherche de Tools : les autres outils de recherche partent de ces résultats. Les systèmes déjà visités sont écartés (kept faux).",
    readOnly: true,
    inputSchema: {
      type: 'object',
      properties: {
        search: { type: 'string', description: "Nom d'une recherche enregistrée (ex. Stratum) ; les autres critères donnés la complètent." },
        origin: { type: 'string', maxLength: 100, description: 'Système de départ. Absent : position du commandant.' },
        destination: { type: 'string', maxLength: 100, description: "Système d'arrivée, pour chercher le long du trajet." },
        radius: { type: 'number', exclusiveMinimum: 0, description: 'Années-lumière autour du départ ou du trajet, 100 par défaut.' },
        subtypes: { ...NAMES, description: "Types d'astre (ex. High metal content world, Earth-like world, Neutron Star)." },
        atmospheres: { ...NAMES, description: 'Atmosphères (ex. Thin Carbon dioxide, Thin Ammonia, No atmosphere).' },
        volcanismTypes: { ...NAMES, description: 'Volcanismes (ex. Water Geysers, No volcanism).' },
        temperature: { ...RANGE, description: 'Température en kelvins.' },
        gravity: { ...RANGE, description: 'Gravité en g.' },
        distanceToArrival: { ...RANGE, description: "Distance à l'étoile d'arrivée, en secondes-lumière." },
        pressure: { ...RANGE, description: 'Pression en atmosphères.' },
        minBiologicalSignals: { type: 'integer', minimum: 0, description: 'Signaux biologiques au moins.' },
        minMappingValue: { type: 'integer', minimum: 0, description: 'Valeur de cartographie au moins, en crédits.' },
        updatedBefore: { type: 'string', pattern: '^\\d{4}-\\d{2}-\\d{2}$', description: 'Données plus anciennes que cette date (AAAA-MM-JJ).' },
        count: { type: 'integer', minimum: 1, maximum: 50, description: 'Systèmes à lister, 10 par défaut, du plus proche au plus loin.' },
      },
      additionalProperties: false,
    },
    run: async (args: SearchArguments) => {
      const store = useBodySearchStore()
      if (store.searching) throw new Error('Une recherche est déjà en cours : réessaie dans quelques secondes.')
      await store.loadSearches()
      const saved = args.search ? findByName(store.searches, args.search, 'Recherche enregistrée', search => [search.name, search.code ?? '']) : null
      const wanted = criteriaFrom(args, saved?.criteria ?? emptyCriteria())
      if (saved) store.applySearch(saved)
      else store.clearCriteria()
      store.criteria = wanted
      if (!store.origin) throw new Error('Position du commandant inconnue : indique un système de départ (origin).')
      await store.run()
      const systems = store.result?.systems ?? []
      return {
        from: store.searchedFrom,
        // Astres correspondants dans la galaxie ; Tools n'en garde que les plus proches.
        totalBodies: store.result?.total ?? 0,
        systemsFound: systems.length,
        systemsKept: store.chosenSystems.length,
        systems: systems.slice(0, args.count ?? 10).map(systemView),
      }
    },
  },
  {
    name: 'elite_check_first_footfall',
    title: 'Vérifier le bonus ×5',
    description: "Vérifie si quelqu'un a déjà marché sur les planètes gardées de la dernière recherche (bonus ×5 d'exobiologie perdu) et écarte celles déjà foulées. Peut durer : si finished est faux, rappelle l'outil pour la suite.",
    readOnly: true,
    inputSchema: { type: 'object', properties: {}, additionalProperties: false },
    run: async () => {
      const store = useBodySearchStore()
      requireResults()
      if (!store.footfallProgress || !footfallCheck) footfallCheck = store.checkFootfalls()
      const finished = await waitFor(footfallCheck)
      if (!finished) return { finished: false, progress: store.footfallProgress }
      const stopped = await footfallCheck === null
      const known = [...store.footfalls.values()]
      return {
        finished: !stopped,
        note: stopped ? "Vérification arrêtée par l'utilisateur ou par une panne de la source." : undefined,
        neverFootfalled: known.filter(value => value === false).length,
        unknown: known.filter(value => value === null).length,
        alreadyFootfalledAndRemoved: known.filter(value => value === true).length,
        systemsKept: store.chosenSystems.length,
        nearestKept: store.chosenSystems.slice(0, 10).map(systemView),
      }
    },
  },
  {
    name: 'elite_create_route',
    title: 'Créer un itinéraire',
    description: 'Crée un itinéraire avec les planètes gardées de la dernière recherche, dans l\'ordre le plus court. Pour le suivre ensuite : elite_follow_route ; pour le montrer : tools_show_page, page elite_itineraries.',
    readOnly: false,
    inputSchema: {
      type: 'object',
      properties: {
        name: { type: 'string', minLength: 1, maxLength: 100, description: "Nom de l'itinéraire." },
        jumpRange: { type: 'number', minimum: 1, maximum: 500, description: 'Portée de saut en années-lumière. Absente : celle du vaisseau piloté, à vide.' },
        systems: { type: 'array', items: { type: 'string' }, minItems: 1, description: 'Systèmes à prendre parmi les résultats. Absent : tous ceux qui sont gardés.' },
      },
      required: ['name'],
      additionalProperties: false,
    },
    run: async (args: { name: string; jumpRange?: number; systems?: string[] }) => {
      const store = useBodySearchStore()
      const found = requireResults()
      const range = args.jumpRange ?? Math.floor(useShipStore().info?.maxJumpRangeLy ?? 0)
      if (range < 1) throw new Error('Portée du vaisseau inconnue : indique jumpRange.')
      if (args.systems) {
        const wanted = args.systems.map(name => findByName(found, name, 'Système', system => [system.name]).id64)
        store.chooseAll(system => wanted.includes(system.id64))
      }
      if (store.chosenSystems.length === 0) throw new Error('Aucune planète gardée : elles sont toutes déjà visitées ou foulées. Choisis des systèmes avec systems.')
      const systemCount = store.chosenSystems.length
      const { id, source } = await store.createItinerary(args.name.trim(), range)
      await useItineraryStore().fetchItineraries()
      return { done: 'Itinéraire créé', id, name: args.name.trim(), from: source, jumpRange: range, systems: systemCount }
    },
  },
  {
    name: 'elite_save_search',
    title: 'Enregistrer une recherche',
    description: 'Enregistre les critères de la dernière recherche sous un nom, pour les relancer plus tard avec elite_search_bodies.',
    readOnly: false,
    inputSchema: {
      type: 'object',
      properties: { name: { type: 'string', minLength: 1, maxLength: 100, description: 'Nom de la recherche.' } },
      required: ['name'],
      additionalProperties: false,
    },
    run: async (args: { name: string }) => {
      requireResults()
      const store = useBodySearchStore()
      await store.saveAs(args.name.trim(), false)
      return { done: 'Recherche enregistrée', name: store.activeSearch?.name }
    },
  },
]
