import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import type { CargoStock } from '@/modules/EliteDangerous/engineering/types/engineering.types'
import type { FuelLevel, ShipInfo } from '@/modules/EliteDangerous/ship/types/ship.types'

// État du vaisseau piloté. Ne connaît ni la source de ces données, ni les pages qui les lisent.
export const useShipStore = defineStore('eliteShip', () => {
  const fuel = ref<FuelLevel | null>(null)
  const fuelCapacity = ref<number | null>(null)
  const info = ref<ShipInfo | null>(null)
  // Contenu de la soute, drones compris ; null tant que le jeu ne l'a pas donné.
  const cargo = ref<CargoStock | null>(null)
  const cargoCapacity = ref<number | null>(null)
  // Une unité pèse une tonne.
  const cargoTonnes = computed(() => (cargo.value?.items ?? []).reduce((sum, line) => sum + line.count, 0))

  function updateFuel(main: number, reservoir: number) {
    fuel.value = { main, reservoir, capacity: fuelCapacity.value }
  }

  // Donnée à l'embarquement et à chaque changement d'équipement.
  function setFuelCapacity(capacity: number) {
    fuelCapacity.value = capacity
    if (fuel.value) fuel.value = { ...fuel.value, capacity }
  }

  function setInfo(ship: ShipInfo) {
    info.value = ship
  }

  // Journal et Cargo.json sont lus à part : un relevé plus ancien peut arriver en dernier.
  function setCargo(stock: CargoStock) {
    if (cargo.value && cargo.value.at > stock.at) return
    cargo.value = stock
  }

  function setCargoCapacity(tonnes: number) {
    cargoCapacity.value = tonnes
  }

  function reset() {
    fuel.value = null
    fuelCapacity.value = null
    info.value = null
    cargo.value = null
    cargoCapacity.value = null
  }

  return { fuel, info, cargo, cargoCapacity, cargoTonnes, updateFuel, setFuelCapacity, setInfo, setCargo, setCargoCapacity, reset }
})
