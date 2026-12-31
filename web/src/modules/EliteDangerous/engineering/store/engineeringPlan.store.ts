import { defineStore } from 'pinia'
import { ref } from 'vue'
import * as engineeringFetch from '../fetch/engineering.fetch'
import type { Blueprint, CraftKey, CraftRecipe, CraftWish, EngineerPlan, NewWishlistLine, WishlistChange, WishlistLine } from '../types/engineering.types'

// Plans et recettes connus, wishlist et ordre de passage, tels que l'API les rend.
export const useEngineeringPlanStore = defineStore('eliteEngineeringPlan', () => {
  const blueprints = ref<Blueprint[]>([])
  const wishlist = ref<WishlistLine[]>([])
  const crafts = ref<CraftRecipe[]>([])
  const craftWishes = ref<CraftWish[]>([])
  const engineerPlans = ref<EngineerPlan[]>([])

  async function load() {
    const [blueprintResponse, wishlistResponse, craftResponse, craftWishResponse] = await Promise.all([
      engineeringFetch.fetchShipBlueprints(),
      engineeringFetch.fetchWishlist(),
      engineeringFetch.fetchCrafts(),
      engineeringFetch.fetchCraftWishes(),
    ])
    blueprints.value = blueprintResponse.data
    wishlist.value = wishlistResponse.data
    crafts.value = craftResponse.data
    craftWishes.value = craftWishResponse.data
  }

  // Une réponse dépassée par une demande plus récente est ignorée ; une wishlist inchangée ne relance pas la liste de courses.
  let latestWishlist = 0

  async function loadWishlist() {
    const request = ++latestWishlist
    const { data } = await engineeringFetch.fetchWishlist()
    if (request === latestWishlist && JSON.stringify(data) !== JSON.stringify(wishlist.value)) wishlist.value = data
  }

  // Une ligne changée déplace les essais des autres. La ligne est déjà enregistrée : un échec ici ne doit pas passer pour le sien.
  async function refreshRolls() {
    try {
      await loadWishlist()
    } catch (e) {
      console.warn('[EliteEngineering] Essais de la wishlist non relus', e)
    }
  }

  function blueprintsFor(target: string, experimental: boolean): Blueprint[] {
    return blueprints.value.filter(blueprint => blueprint.target === target && blueprint.experimental === experimental)
  }

  async function addLine(line: NewWishlistLine) {
    const { data } = await engineeringFetch.addWishlistLine(line)
    wishlist.value = [...wishlist.value, data]
    await refreshRolls()
    return wishlist.value.find(known => known.id === data.id) ?? data
  }

  async function updateLine(lineId: number, change: WishlistChange) {
    const { data } = await engineeringFetch.updateWishlistLine(lineId, change)
    wishlist.value = wishlist.value.map(line => line.id === lineId ? data : line)
    await refreshRolls()
    return wishlist.value.find(known => known.id === lineId) ?? data
  }

  const sameCraft = (a: CraftKey, b: CraftKey) =>
    a.kind === b.kind && a.target === b.target && a.name === b.name && a.grade === b.grade

  function craftQuantity(commanderFid: string, craft: CraftKey): number {
    return craftWishes.value.find(wish => wish.commanderFid === commanderFid && sameCraft(wish, craft))?.quantity ?? 0
  }

  // Quantité 0 : la recette sort de la wishlist.
  async function saveCraftWish(commanderFid: string, craft: CraftKey, quantity: number) {
    const wish = { commanderFid, kind: craft.kind, target: craft.target, name: craft.name, grade: craft.grade, quantity }
    await engineeringFetch.saveCraftWish(wish)
    const known = craftWishes.value.some(entry => entry.commanderFid === commanderFid && sameCraft(entry, craft))
    craftWishes.value = known
      ? craftWishes.value
        .map(entry => entry.commanderFid === commanderFid && sameCraft(entry, craft) ? wish : entry)
        .filter(entry => entry.quantity > 0)
      : [...craftWishes.value, wish]
  }

  // Une réponse dépassée par un saut ou un ramassage plus récent est ignorée.
  let latestPlan = 0

  async function loadEngineerPlans(from: { x: number; y: number; z: number } | null) {
    const request = ++latestPlan
    const { data } = await engineeringFetch.fetchEngineerPlans(from)
    if (request === latestPlan) engineerPlans.value = data
  }

  async function removeLine(lineId: number) {
    await engineeringFetch.removeWishlistLine(lineId)
    wishlist.value = wishlist.value.filter(line => line.id !== lineId)
    await refreshRolls()
  }

  // Compte déconnecté : plans et recettes, les mêmes pour tous, restent.
  function clear() {
    latestPlan++
    latestWishlist++
    wishlist.value = []
    craftWishes.value = []
    engineerPlans.value = []
  }

  return {
    blueprints, wishlist, crafts, craftWishes, engineerPlans, load, loadWishlist, blueprintsFor, addLine, updateLine, removeLine,
    craftQuantity, saveCraftWish, loadEngineerPlans, clear,
  }
})
