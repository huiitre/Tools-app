import { defineStore } from 'pinia'
import { ref } from 'vue'
import { useGameItemsStore } from '@/modules/EliteDangerous/shared/store/gameItems.store'
import type { Stock } from '@/modules/EliteDangerous/shared/types/stock.types'
import type { ShipLockerStock } from '../types/commander.types'

// Quantité maximum d'un matériau selon son grade, de 1 à 5 : la même pour les bruts, les fabriqués et les encodés.
const MAX_COUNT_BY_GRADE = [300, 250, 200, 150, 100]

// Ce que le commandant en jeu possède sur lui, quel que soit son vaisseau ; null tant que le jeu ne l'a pas donné.
export const useInventoryStore = defineStore('eliteInventory', () => {
  const materials = ref<Stock | null>(null)
  const shipLocker = ref<ShipLockerStock | null>(null)
  const catalogue = useGameItemsStore()

  function setMaterials(stock: Stock) {
    materials.value = stock
  }

  // Sans limite tant que le grade n'est pas connu.
  function maxCount(symbol: string): number {
    const grade = catalogue.items.get(symbol)?.grade
    return grade ? MAX_COUNT_BY_GRADE[grade - 1] : Infinity
  }

  // Le journal annonce tout ce qui est ramassé, même ce que le jeu perd une fois le maximum atteint.
  // Gain ou dépense, jamais sous zéro. Dépense d'un objet absent des matériaux (marchandise) : rien ne change.
  function changeMaterial(symbol: string, delta: number, at: string) {
    if (!materials.value) return
    const { items } = materials.value
    const known = items.some(line => line.symbol === symbol)
    if (!known && delta < 0) return
    const max = maxCount(symbol)
    materials.value = {
      items: known
        ? items.map(line => line.symbol === symbol ? { symbol, count: Math.min(max, Math.max(0, line.count + delta)) } : line)
        : [...items, { symbol, count: Math.min(max, delta) }],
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
