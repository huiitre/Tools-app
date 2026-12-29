import type { ModuleStorage } from '../types/ship.types'

// Suivi de la réserve entre deux relevés du jeu : le commandant est dans l'équipement de la station du dernier relevé.

export function storeModule(storage: ModuleStorage, item: string, marketId: number): ModuleStorage {
  const system = marketId === storage.marketId ? storage.system : null
  return { ...storage, modules: [...storage.modules, { item, storageSlot: null, marketId, system }] }
}

export function retrieveModule(storage: ModuleStorage, item: string, marketId: number): ModuleStorage {
  const at = (market: number | null) => storage.modules.findIndex(module => module.item === item && module.marketId === market)
  // Pas sur place : c'est un transfert arrivé depuis le dernier relevé.
  return without(storage, at(marketId) >= 0 ? at(marketId) : at(null))
}

export function sellStoredModule(storage: ModuleStorage, item: string, storageSlot: number): ModuleStorage {
  return without(storage, remoteIndex(storage, item, storageSlot))
}

export function transferModule(storage: ModuleStorage, item: string, storageSlot: number): ModuleStorage {
  const index = remoteIndex(storage, item, storageSlot)
  return { ...storage, modules: storage.modules.map((module, position) => position === index ? { ...module, marketId: null, system: null } : module) }
}

// Un module rangé depuis le dernier relevé n'a pas encore de numéro connu : il se retrouve par son nom.
function remoteIndex(storage: ModuleStorage, item: string, storageSlot: number): number {
  const index = storage.modules.findIndex(module => module.storageSlot === storageSlot)
  return index >= 0 ? index : storage.modules.findIndex(module => module.storageSlot === null && module.item === item)
}

const without = (storage: ModuleStorage, index: number): ModuleStorage =>
  index < 0 ? storage : { ...storage, modules: storage.modules.filter((_, position) => position !== index) }
