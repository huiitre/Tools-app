import { defineStore } from 'pinia'
import { ref } from 'vue'

// Vaisseau à comparer : possédé (id : son numéro), projet (id : le sien) ou d'usine (id : son symbole).
export interface ComparedShip {
  kind: 'fleet' | 'builds' | 'game'
  id: string
}

export const MAX_COMPARED = 3

export const sameShip = (a: ComparedShip, b: ComparedShip) => a.kind === b.kind && a.id === b.id

// Vaisseaux choisis dans « Comparer », gardés en passant d'une page à l'autre.
export const useShipComparisonStore = defineStore('eliteShipComparison', () => {
  const ships = ref<ComparedShip[]>([])

  // Au complet, le dernier laisse sa place.
  function add(ship: ComparedShip) {
    if (ships.value.some(candidate => sameShip(candidate, ship))) return
    ships.value = [...ships.value.slice(0, MAX_COMPARED - 1), ship]
  }

  function replace(old: ComparedShip, ship: ComparedShip) {
    ships.value = ships.value.map(candidate => sameShip(candidate, old) ? ship : candidate)
  }

  function remove(ship: ComparedShip) {
    ships.value = ships.value.filter(candidate => !sameShip(candidate, ship))
  }

  function clear() {
    ships.value = []
  }

  return { ships, add, replace, remove, clear }
})
