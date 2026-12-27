import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import * as engineeringFetch from '../fetch/engineering.fetch'
import type { Blueprint, CraftKey, CraftRecipe, CraftWish, EngineerPlan, EngineeringFleet, NewWishlistLine, ShoppingList, WishlistChange, WishlistLine } from '../types/engineering.types'
import { CRAFT_KINDS } from '../utils/engineeringLabels'

// Page Ingénierie : vaisseaux du commandant, plans connus et wishlist, tels que l'API les rend.
export const useEngineeringPlanStore = defineStore('eliteEngineeringPlan', () => {
  const fleets = ref<EngineeringFleet[]>([])
  const blueprints = ref<Blueprint[]>([])
  const wishlist = ref<WishlistLine[]>([])
  const crafts = ref<CraftRecipe[]>([])
  const craftWishes = ref<CraftWish[]>([])
  const engineerPlans = ref<EngineerPlan[]>([])
  const shoppingLists = ref<ShoppingList[]>([])
  let shoppingRequest = 0

  // Choix d'affichage gardés en passant d'une page à l'autre.
  const view = ref<'ships' | 'crafts' | 'shopping' | 'engineers'>('ships')
  const shipSource = ref<'fleet' | 'builds' | 'game' | 'compare'>('fleet')
  const craftKind = ref(CRAFT_KINDS[0].kind)

  // Le commandant le plus récemment mis à jour (l'API les rend dans cet ordre).
  const fleet = computed(() => fleets.value[0] ?? null)

  async function load() {
    const [fleetResponse, blueprintResponse, wishlistResponse, craftResponse, craftWishResponse] = await Promise.all([
      engineeringFetch.fetchEngineeringFleet(),
      engineeringFetch.fetchShipBlueprints(),
      engineeringFetch.fetchWishlist(),
      engineeringFetch.fetchCrafts(),
      engineeringFetch.fetchCraftWishes(),
    ])
    fleets.value = fleetResponse.data
    blueprints.value = blueprintResponse.data
    wishlist.value = wishlistResponse.data
    crafts.value = craftResponse.data
    craftWishes.value = craftWishResponse.data
  }

  async function loadWishlist() {
    const { data } = await engineeringFetch.fetchWishlist()
    wishlist.value = data
  }

  function blueprintsFor(target: string, experimental: boolean): Blueprint[] {
    return blueprints.value.filter(blueprint => blueprint.target === target && blueprint.experimental === experimental)
  }

  async function addLine(line: NewWishlistLine) {
    const { data } = await engineeringFetch.addWishlistLine(line)
    wishlist.value = [...wishlist.value, data]
  }

  async function updateLine(lineId: number, change: WishlistChange) {
    const { data } = await engineeringFetch.updateWishlistLine(lineId, change)
    wishlist.value = wishlist.value.map(line => line.id === lineId ? data : line)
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

  // Relue à chaque ramassage en jeu : seule la réponse de la dernière demande compte.
  async function loadShoppingLists(shipId: number | null, buildId: number | null) {
    const request = ++shoppingRequest
    const { data } = await engineeringFetch.fetchShoppingLists(shipId, buildId)
    if (request === shoppingRequest) shoppingLists.value = data
  }

  async function removeLine(lineId: number) {
    await engineeringFetch.removeWishlistLine(lineId)
    wishlist.value = wishlist.value.filter(line => line.id !== lineId)
  }

  return {
    fleets, blueprints, wishlist, crafts, craftWishes, shoppingLists, engineerPlans, fleet, view, shipSource, craftKind, load, loadWishlist, blueprintsFor, addLine, updateLine, removeLine,
    craftQuantity, saveCraftWish, loadShoppingLists, loadEngineerPlans,
  }
})
