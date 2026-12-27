import { findByName, matchByName } from '@/modules/Core/AiTools/aiToolNames'
import { fetchCommanderProfiles } from '@/modules/EliteDangerous/commander/fetch/commander.fetch'
import { useCommanderStore } from '@/modules/EliteDangerous/commander/store/commander.store'
import type { CommanderProfile } from '@/modules/EliteDangerous/commander/types/commander.types'
import { evaluateBuild, fetchFleetShip, fetchShipBuilds, fetchShipOffers, fetchStockShip } from '@/modules/EliteDangerous/engineering/fetch/outfitting.fetch'
import type { BuildSheet, FittedModule, ShipBuild, ShipOffer } from '@/modules/EliteDangerous/engineering/types/outfitting.types'
import type { FleetShip } from '@/modules/EliteDangerous/ship/types/ship.types'
import { shipTypeLabel } from '@/modules/EliteDangerous/ship/utils/shipNames'

// Vaisseaux et projets du commandant, lus sans toucher à la page Ingénierie ouverte.
export interface CommanderShips {
  fleet: CommanderProfile
  builds: ShipBuild[]
}

// shipId : vaisseau possédé dont vient l'équipement, null s'il n'y en a pas.
export interface NamedSheet {
  label: string
  sheet: BuildSheet
  shipId: number | null
}

export async function readShips(): Promise<CommanderShips> {
  const [fleets, builds] = await Promise.all([fetchCommanderProfiles(), fetchShipBuilds()])
  // Le commandant en jeu, sinon le dernier mis à jour, comme la page Ingénierie.
  const fid = useCommanderStore().commander?.fid ?? fleets.data[0]?.commanderFid
  const fleet = fleets.data.find(candidate => candidate.commanderFid === fid)
  if (!fleet) throw new Error('Commandant inconnu : laisse Tools lire le journal du jeu.')
  return { fleet, builds: builds.data.filter(build => build.commanderFid === fleet.commanderFid) }
}

export function shipLabel(ship: FleetShip): string {
  return [shipTypeLabel(ship.type), ship.name ? `« ${ship.name} »` : '', ship.ident ?? ''].filter(part => part !== '').join(' ')
}

export const shipNames = (ship: FleetShip): string[] => [shipLabel(ship), shipTypeLabel(ship.type), ship.name ?? '', ship.ident ?? '']
export const buildNames = (build: ShipBuild): string[] => [build.name]

// Un projet, sinon un vaisseau possédé, sinon un vaisseau neuf du jeu.
export async function findSheet({ fleet, builds }: CommanderShips, query: string): Promise<NamedSheet> {
  if (matchByName(builds, query, buildNames).length > 0) {
    const build = findByName(builds, query, 'Projet', buildNames)
    return { label: `Projet « ${build.name} »`, sheet: (await evaluateBuild(build.ship, build.modules)).data, shipId: build.sourceShipId }
  }
  if (matchByName(fleet.ships, query, shipNames).length > 0) {
    const ship = findByName(fleet.ships, query, 'Vaisseau', shipNames)
    return { label: shipLabel(ship), sheet: (await fetchFleetShip(fleet.commanderFid, ship.shipId)).data, shipId: ship.shipId }
  }
  const offers = (await fetchShipOffers()).data.filter(offer => offer.known)
  const offer = findByName(offers, query, 'Projet ou vaisseau', (candidate: ShipOffer) => [candidate.name])
  return { label: `${offer.name} neuf`, sheet: (await fetchStockShip(offer.symbol)).data, shipId: null }
}

export function fittedLabel(module: FittedModule): string {
  return [`${module.class}${module.rating}`, module.name, module.mount ?? '', module.preEngineered ? '(pré-amélioré)' : ''].filter(part => part !== '').join(' ')
}

export function sheetView({ label, sheet }: NamedSheet) {
  return { name: label, ship: shipTypeLabel(sheet.ship), statistics: sheet.statistics, problems: sheet.problems }
}

export function slotsView(sheet: BuildSheet) {
  return sheet.slots.map(({ slot, category, size, module }) => ({
    slot,
    category,
    size,
    module: module && fittedLabel(module),
    blueprint: module?.engineering?.blueprint,
    grade: module?.engineering?.grade,
    experimental: module?.engineering?.experimental,
  }))
}
