import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { useCommanderStore } from '@/modules/EliteDangerous/commander/store/commander.store'
import type { ModuleStorage } from '../types/ship.types'
import { retrieveModule, sellStoredModule, storeModule, transferModule } from '../utils/moduleStorage'

// Modules en réserve de chaque commandant lu dans le journal ; inconnus de l'API, donc absents là où le jeu n'est pas installé.
export const useModuleStorageStore = defineStore('eliteModuleStorage', () => {
  const commander = useCommanderStore()

  // Par FID : l'historique relu peut mêler plusieurs commandants.
  const byCommander = ref<Record<string, ModuleStorage>>({})
  // null : réserve pas encore relevée.
  const storage = computed<ModuleStorage | null>(() => byCommander.value[commander.shownFid ?? ''] ?? null)

  function set(reading: ModuleStorage) {
    const fid = commander.commander?.fid
    if (fid) byCommander.value[fid] = reading
  }

  // Sans relevé complet, un changement seul ne dit rien de la réserve.
  function change(rule: (storage: ModuleStorage) => ModuleStorage) {
    const fid = commander.commander?.fid
    if (fid && byCommander.value[fid]) byCommander.value[fid] = rule(byCommander.value[fid])
  }

  const store = (item: string, marketId: number) => change(known => storeModule(known, item, marketId))
  const retrieve = (item: string, marketId: number) => change(known => retrieveModule(known, item, marketId))
  const sell = (item: string, storageSlot: number) => change(known => sellStoredModule(known, item, storageSlot))
  const transfer = (item: string, storageSlot: number) => change(known => transferModule(known, item, storageSlot))

  function reset() {
    byCommander.value = {}
  }

  return { storage, set, store, retrieve, sell, transfer, reset }
})
