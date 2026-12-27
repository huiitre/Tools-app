import { defineStore } from 'pinia'
import { ref } from 'vue'
import type { Stock } from '@/modules/EliteDangerous/shared/types/stock.types'
import type { ShipLockerStock } from '../types/commander.types'

// Ce que le commandant en jeu possède sur lui, quel que soit son vaisseau ; null tant que le jeu ne l'a pas donné.
export const useInventoryStore = defineStore('eliteInventory', () => {
  const materials = ref<Stock | null>(null)
  const shipLocker = ref<ShipLockerStock | null>(null)

  function setMaterials(stock: Stock) {
    materials.value = stock
  }

  // Gain ou dépense, jamais sous zéro. Dépense d'un objet absent des matériaux (marchandise) : rien ne change.
  function changeMaterial(symbol: string, delta: number, at: string) {
    if (!materials.value) return
    const { items } = materials.value
    const known = items.some(line => line.symbol === symbol)
    if (!known && delta < 0) return
    materials.value = {
      items: known
        ? items.map(line => line.symbol === symbol ? { symbol, count: Math.max(0, line.count + delta) } : line)
        : [...items, { symbol, count: delta }],
      at,
    }
  }

  // Journal et ShipLocker.json sont lus à part : un relevé plus ancien peut arriver en dernier.
  function setShipLocker(stock: ShipLockerStock) {
    if (shipLocker.value && shipLocker.value.at > stock.at) return
    shipLocker.value = stock
  }

  function reset() {
    materials.value = null
    shipLocker.value = null
  }

  return { materials, shipLocker, setMaterials, changeMaterial, setShipLocker, reset }
})
