import { defineStore } from 'pinia'
import { ref } from 'vue'
import type { FuelLevel, ShipInfo } from '@/modules/EliteDangerous/ship/types/ship.types'

// État du vaisseau piloté. Ne connaît ni la source de ces données, ni les pages qui les lisent.
export const useShipStore = defineStore('eliteShip', () => {
  const fuel = ref<FuelLevel | null>(null)
  const fuelCapacity = ref<number | null>(null)
  const info = ref<ShipInfo | null>(null)
  // Tonnes de cargaison à bord.
  const cargoTonnes = ref(0)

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

  function setCargo(tonnes: number) {
    cargoTonnes.value = tonnes
  }

  function reset() {
    fuel.value = null
    fuelCapacity.value = null
    info.value = null
    cargoTonnes.value = 0
  }

  return { fuel, info, cargoTonnes, updateFuel, setFuelCapacity, setInfo, setCargo, reset }
})
