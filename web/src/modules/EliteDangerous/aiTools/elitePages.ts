import { findByName, matchByName } from '@/modules/Core/AiTools/aiToolNames'
import type { AiPage, AiPageItem } from '@/modules/Core/AiTools/aiTools.types'
import { findRoute } from './itinerary.aiTools'
import { buildNames, readShips, shipLabel, shipNames } from './ships'

async function findItinerary(name: string): Promise<AiPageItem> {
  const route = await findRoute(name)
  return { label: route.name, query: { open: route.id } }
}

// Un projet l'emporte sur un vaisseau possédé, comme dans les autres outils.
async function findShip(name: string): Promise<AiPageItem> {
  const { fleet, builds } = await readShips()
  if (matchByName(builds, name, buildNames).length > 0) {
    const build = findByName(builds, name, 'Projet', buildNames)
    return { label: `Projet « ${build.name} »`, query: { build: String(build.id) } }
  }
  const ship = findByName(fleet.ships, name, 'Projet ou vaisseau possédé', shipNames)
  return { label: shipLabel(ship), query: { ship: String(ship.shipId) } }
}

export const ELITE_AI_PAGES: AiPage[] = [
  { name: 'elite_dashboard', description: 'système actuel, ses astres et ses espèces.', route: 'elite_dangerous_current_system' },
  { name: 'elite_galaxy_map', description: 'carte galactique.', route: 'elite_dangerous_galaxy' },
  { name: 'elite_body_search', description: 'résultats de la dernière recherche de corps célestes.', route: 'elite_dangerous_search_bodies' },
  { name: 'elite_system_search', description: 'résultats de la dernière recherche de systèmes.', route: 'elite_dangerous_search_systems' },
  { name: 'elite_travel_planner', description: "calcul d'un trajet d'un système à un autre, dernier résultat.", route: 'elite_dangerous_search_travel' },
  { name: 'elite_itineraries', description: "itinéraires ; item : le nom de l'un d'eux. L'ouvrir le fait suivre, comme un clic, sauf s'il est en pause ou qu'un autre est affiché.", route: 'elite_dangerous_itinerary', findItem: findItinerary },
  { name: 'elite_ships', description: "vaisseaux et projets, équipement et fiche ; item : un projet ou un vaisseau possédé.", route: 'elite_dangerous_engineering', query: { view: 'ships' }, findItem: findShip },
  { name: 'elite_shopping_list', description: "matériaux qui manquent pour la wishlist et échanges chez les courtiers.", route: 'elite_dangerous_engineering', query: { view: 'shopping' } },
  { name: 'elite_engineers', description: 'ingénieurs à voir ou à débloquer.', route: 'elite_dangerous_engineering', query: { view: 'engineers' } },
  { name: 'elite_crafts', description: 'recettes à pied, de synthèse et de courtier.', route: 'elite_dangerous_engineering', query: { view: 'crafts' } },
  { name: 'elite_fleet_carrier', description: 'fleet carrier.', route: 'elite_dangerous_fleet_carrier' },
  { name: 'elite_statistics', description: 'statistiques de jeu.', route: 'elite_dangerous_statistics' },
]
