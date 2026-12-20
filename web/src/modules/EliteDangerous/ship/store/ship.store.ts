import { defineStore } from 'pinia'
import { ref } from 'vue'
import type { FuelLevel } from '@/modules/EliteDangerous/ship/types/ship.types'

// État du vaisseau piloté. Ne connaît ni la source de ces données, ni les pages qui les lisent.
export const useShipStore = defineStore('eliteShip', () => {
  const fuel = ref<FuelLevel | null>(null)
  const fuelCapacity = ref<number | null>(null)

  function updateFuel(main: number, reservoir: number) {
    fuel.value = { main, reservoir, capacity: fuelCapacity.value }
  }

  // Donnée à l'embarquement et à chaque changement d'équipement.
  function setFuelCapacity(capacity: number) {
    fuelCapacity.value = capacity
    if (fuel.value) fuel.value = { ...fuel.value, capacity }
  }

  function reset() {
    fuel.value = null
    fuelCapacity.value = null
  }

  return { fuel, updateFuel, setFuelCapacity, reset }
})
