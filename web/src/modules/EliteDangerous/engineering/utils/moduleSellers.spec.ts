import { describe, expect, it } from 'vitest'
import type { FittedModule, ModuleSeller, ShipBuild } from '../types/outfitting.types'
import { modulesToBuy, sellerLines, shipToBuy, unsearchedModules, unsoldItems, wantedModule, wantedShip } from './moduleSellers'
import type { NewModule } from './newModules'

const line = (item: string, count = 1, owned = 0, preEngineered = false): NewModule =>
  ({ module: { key: item, item, preEngineered } as FittedModule, count, owned, systems: [] })
const station = (name: string, ...modules: string[]): ModuleSeller =>
  ({ station: name, system: 'Sol', systemId: 1, needsPermit: false, distance: 1, distanceToArrival: 1, pad: 'L', readAt: null, modules })
const never = () => false

describe('stations qui vendent les achats d\'un projet', () => {
  it('ne cherche ni ce qui est en réserve ni un préconçu', () => {
    const lines = [line('Scoop'), line('hull', 1, 1), line('cannon', 3, 2), line('drive', 1, 0, true)]
    expect(modulesToBuy(lines)).toEqual([lines[0], lines[2]])
    expect(unsearchedModules(lines)).toEqual([lines[3]])
  })

  it('achète le vaisseau d\'un projet parti de l\'usine, pas celui d\'une copie', () => {
    expect(shipToBuy({ ship: 'lakonminer', sourceShipId: null } as ShipBuild)).toBe('lakonminer')
    expect(shipToBuy({ ship: 'lakonminer', sourceShipId: 0 } as ShipBuild)).toBeNull()
  })

  it('dit ce que chaque station vend, ce qui lui manque, et ce qui est introuvable', () => {
    const [ship, scoop, cannon] = [wantedShip('LakonMiner', 'Type-11'), wantedModule(line('Scoop'), 'Scoop'), wantedModule(line('cannon'), 'Cannon')]
    const lines = sellerLines([station('A', 'scoop', 'lakonminer'), station('B', 'lakonminer')], [ship, scoop, cannon], never)

    expect(lines[0]).toMatchObject({ sells: [ship, scoop], lacks: [cannon] })
    expect(lines[1]).toMatchObject({ sells: [ship], lacks: [scoop, cannon] })
    expect(unsoldItems(lines, [ship, scoop, cannon])).toEqual([cannon])
  })

  it('met en dernier un système à permis, sauf si le commandant y est déjà allé', () => {
    const stations = [{ ...station('Jameson'), systemId: 2, needsPermit: true }, { ...station('CQC'), systemId: 3, needsPermit: true }, station('Ouverte')]
    const lines = sellerLines(stations, [], id => id === 2)

    expect(lines.map(({ seller, permitRequired }) => [seller.station, permitRequired])).toEqual([['Jameson', false], ['Ouverte', false], ['CQC', true]])
  })
})
