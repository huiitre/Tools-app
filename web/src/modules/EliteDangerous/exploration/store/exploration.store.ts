import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import type { BodyMapping, BodyScan, UnsoldExploration } from '@/modules/EliteDangerous/exploration/types/exploration.types'
import {
  enterSystem, newLedger, recordAllBodiesFound, recordDeath, recordFssDiscovery, recordMapping, recordSale, recordScan, unsoldExploration,
} from '@/modules/EliteDangerous/exploration/utils/explorationLedger'

// Données de découverte non vendues, reconstituées depuis tout l'historique du journal.
export const useExplorationStore = defineStore('eliteExploration', () => {
  // Hors réactivité : des milliers de systèmes relus au démarrage. `version` signale chaque changement.
  let ledger = newLedger()
  const version = ref(0)
  const changed = () => { version.value++ }

  const unsold = computed<UnsoldExploration>(() => {
    void version.value
    return unsoldExploration(ledger)
  })

  return {
    unsold,
    setOdyssey: (odyssey: boolean) => { ledger.odyssey = odyssey; changed() },
    enterSystem: (address: number) => { enterSystem(ledger, address); changed() },
    recordScan: (scan: BodyScan) => { recordScan(ledger, scan); changed() },
    recordFssDiscovery: (address: number, name: string, bodyCount: number) => { recordFssDiscovery(ledger, address, name, bodyCount); changed() },
    recordAllBodiesFound: (address: number, name: string, count: number) => { recordAllBodiesFound(ledger, address, name, count); changed() },
    recordMapping: (mapping: BodyMapping) => { recordMapping(ledger, mapping); changed() },
    recordSale: (systemNames: string[]) => { recordSale(ledger, systemNames); changed() },
    recordDeath: () => { recordDeath(ledger); changed() },
    reset: () => { ledger = newLedger(); changed() },
  }
})
