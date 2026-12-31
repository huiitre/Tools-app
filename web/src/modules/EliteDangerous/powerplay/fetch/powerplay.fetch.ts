import { clientCore } from '@/services/axiosInstance'
import type { GalaxyPosition } from '@/modules/EliteDangerous/search/types/search.types'
import type { PowerplaySearchRequest, PowerplaySearchResult, StationOffer, StationPlace, StationService } from '../types/powerplay.types'

export function fetchPowerplaySystems(request: PowerplaySearchRequest) {
  const params = new URLSearchParams({ power: request.power, objective: request.objective })
  request.states.forEach(state => params.append('states', state))
  if (request.system) params.set('system', request.system)
  if (request.service) params.set('service', request.service)
  if (request.inSpace) params.set('inSpace', 'true')
  if (request.avoidAnarchy) params.set('avoidAnarchy', 'true')
  if (request.position) {
    params.set('x', String(request.position.x))
    params.set('y', String(request.position.y))
    params.set('z', String(request.position.z))
  } else {
    params.set('origin', request.origin)
  }
  return clientCore.get<PowerplaySearchResult>('/elite-dangerous/powerplay/systems', { params })
}

// Marchandises rares en stock, de la station la plus proche à la plus lointaine.
export const fetchRareGoods = (from: GalaxyPosition) =>
  clientCore.get<StationOffer[]>('/elite-dangerous/markets/rare-goods', { params: { x: from.x, y: from.y, z: from.z } })

// Marchandises à bas prix les plus demandées dans ces systèmes, 100 au plus.
export function fetchCheapGoodsBuyers(systemAddresses: number[]) {
  const params = new URLSearchParams()
  systemAddresses.forEach(address => params.append('systems', String(address)))
  return clientCore.get<StationOffer[]>('/elite-dangerous/markets/cheap-goods-buyers', { params })
}

// Deux stations au plus par système, les plus proches de l'étoile, pour 100 systèmes au plus.
export function fetchServiceStations(systemAddresses: number[], service: StationService, inSpace: boolean) {
  const params = new URLSearchParams({ service, inSpace: String(inSpace) })
  systemAddresses.forEach(address => params.append('systems', String(address)))
  return clientCore.get<StationPlace[]>('/elite-dangerous/markets/stations', { params })
}
