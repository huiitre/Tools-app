import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import * as engineeringFetch from '../fetch/engineering.fetch'
import type { Blueprint, EngineeringFleet, NewWishlistLine, WishlistLine } from '../types/engineering.types'

// Page Ingénierie : vaisseaux du commandant, plans connus et wishlist, tels que l'API les rend.
export const useEngineeringPlanStore = defineStore('eliteEngineeringPlan', () => {
  const fleets = ref<EngineeringFleet[]>([])
  const blueprints = ref<Blueprint[]>([])
  const wishlist = ref<WishlistLine[]>([])

  // Le commandant le plus récemment mis à jour (l'API les rend dans cet ordre).
  const fleet = computed(() => fleets.value[0] ?? null)

  async function load() {
    const [fleetResponse, blueprintResponse, wishlistResponse] = await Promise.all([
      engineeringFetch.fetchEngineeringFleet(),
      engineeringFetch.fetchShipBlueprints(),
      engineeringFetch.fetchWishlist(),
    ])
    fleets.value = fleetResponse.data
    blueprints.value = blueprintResponse.data
    wishlist.value = wishlistResponse.data
  }

  function blueprintsFor(target: string, experimental: boolean): Blueprint[] {
    return blueprints.value.filter(blueprint => blueprint.target === target && blueprint.experimental === experimental)
  }

  async function addLine(line: NewWishlistLine) {
    const { data } = await engineeringFetch.addWishlistLine(line)
    wishlist.value = [...wishlist.value, data]
  }

  async function removeLine(lineId: number) {
    await engineeringFetch.removeWishlistLine(lineId)
    wishlist.value = wishlist.value.filter(line => line.id !== lineId)
  }

  return { fleets, blueprints, wishlist, fleet, load, blueprintsFor, addLine, removeLine }
})
