import type { AiTool } from '@/modules/Core/AiTools/aiTools.types'
import { findByName } from '@/modules/Core/AiTools/aiToolNames'
import { useSystemSearchStore } from '@/modules/EliteDangerous/search/store/systemSearch.store'
import { useVisitsStore } from '@/modules/EliteDangerous/search/store/visits.store'
import type { MatchingSystem, SystemSearchCriteria } from '@/modules/EliteDangerous/search/types/search.types'
import {
  ALLEGIANCES, ECONOMIES, FACTION_STATES, GOVERNMENTS, SECURITIES, allegianceLabel, economyLabel, factionStateLabel, governmentLabel, securityLabel,
} from '@/modules/EliteDangerous/search/utils/systemChoices'
import { emptySystemCriteria } from '@/modules/EliteDangerous/search/utils/systemSearchCriteria'
import { NAMES, RANGE, toChoices, toRange, type PartialRange } from './searchArguments'

interface SystemSearchArguments {
  search?: string
  origin?: string
  destination?: string
  radius?: number
  allegiances?: string[]
  factionStates?: string[]
  governments?: string[]
  economies?: string[]
  securities?: string[]
  population?: PartialRange
  maxAgeDays?: number
  count?: number
}

function criteriaFrom(args: SystemSearchArguments, saved: SystemSearchCriteria): SystemSearchCriteria {
  return {
    origin: args.origin ?? saved.origin,
    destination: args.destination ?? saved.destination,
    radius: args.radius ?? saved.radius,
    allegiances: toChoices(args.allegiances, saved.allegiances, ALLEGIANCES, allegianceLabel, 'Allégeance'),
    factionStates: toChoices(args.factionStates, saved.factionStates, FACTION_STATES, factionStateLabel, 'État'),
    governments: toChoices(args.governments, saved.governments, GOVERNMENTS, governmentLabel, 'Gouvernement'),
    economies: toChoices(args.economies, saved.economies, ECONOMIES, economyLabel, 'Économie'),
    securities: toChoices(args.securities, saved.securities, SECURITIES, securityLabel, 'Sécurité'),
    population: toRange(args.population, saved.population),
    maxAgeDays: args.maxAgeDays ?? saved.maxAgeDays,
  }
}

function systemView(system: MatchingSystem) {
  return {
    system: system.name,
    distanceLy: Math.round(system.distance * 10) / 10,
    alreadyVisited: useVisitsStore().hasVisited(system.id64),
    allegiance: system.allegiance && allegianceLabel(system.allegiance),
    factionState: system.factionState && factionStateLabel(system.factionState),
    controllingFaction: system.controllingFaction,
    population: system.population,
    economy: system.economy && economyLabel(system.economy),
    government: system.government && governmentLabel(system.government),
    security: system.security && securityLabel(system.security),
    needsPermit: system.needsPermit,
    reportedAt: system.updatedAt,
  }
}

const choices = (values: string[]) => values.join(', ')

export const SYSTEM_SEARCH_AI_TOOLS: AiTool[] = [
  {
    name: 'elite_search_systems',
    title: 'Chercher des systèmes',
    description: "Cherche des systèmes dans la galaxie (base Spansh), autour d'un système ou le long d'un trajet, du plus proche au plus loin. Allégeance, état et gouvernement : ceux de la faction qui contrôle le système. Remplit la page Recherche de Tools, onglet Systèmes. reportedAt : date du relevé, l'état a pu changer depuis.",
    readOnly: true,
    inputSchema: {
      type: 'object',
      properties: {
        search: { type: 'string', description: "Nom d'une recherche de systèmes enregistrée ; les autres critères donnés la complètent." },
        origin: { type: 'string', maxLength: 100, description: 'Système de départ. Absent : position du commandant.' },
        destination: { type: 'string', maxLength: 100, description: "Système d'arrivée, pour chercher le long du trajet." },
        radius: { type: 'number', exclusiveMinimum: 0, description: 'Années-lumière autour du départ ou du trajet, 100 par défaut.' },
        allegiances: { ...NAMES, description: choices(ALLEGIANCES) },
        factionStates: { ...NAMES, description: `None : aucun état en cours. ${choices(FACTION_STATES)}` },
        governments: { ...NAMES, description: choices(GOVERNMENTS) },
        economies: { ...NAMES, description: `Économie principale. ${choices(ECONOMIES)}` },
        securities: { ...NAMES, description: choices(SECURITIES) },
        population: { ...RANGE, description: 'Habitants.' },
        maxAgeDays: { type: 'integer', minimum: 1, maximum: 3650, description: 'Relevé depuis moins de ce nombre de jours.' },
        count: { type: 'integer', minimum: 1, maximum: 50, description: 'Systèmes à lister, 10 par défaut.' },
      },
      additionalProperties: false,
    },
    run: async (args: SystemSearchArguments) => {
      const store = useSystemSearchStore()
      if (store.searching) throw new Error('Une recherche est déjà en cours : réessaie dans quelques secondes.')
      await store.loadSearches()
      const saved = args.search ? findByName(store.searches, args.search, 'Recherche enregistrée', search => [search.name, search.code ?? '']) : null
      const wanted = criteriaFrom(args, saved ? saved.criteria as SystemSearchCriteria : emptySystemCriteria())
      if (saved) store.applySearch(saved)
      else store.clearCriteria()
      store.criteria = wanted
      if (!store.origin) throw new Error('Position du commandant inconnue : indique un système de départ (origin).')
      await store.run()
      const systems = store.result?.systems ?? []
      return {
        from: store.searchedFrom,
        // Systèmes correspondants dans la galaxie ; Tools n'en garde que les plus proches.
        totalSystems: store.result?.total ?? 0,
        systems: systems.slice(0, args.count ?? 10).map(systemView),
      }
    },
  },
]
