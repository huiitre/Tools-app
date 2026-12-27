import { defineStore } from 'pinia'
import { ref } from 'vue'
import toast from '@/services/toast'
import * as outfittingFetch from '../fetch/outfitting.fetch'
import type { BuildModule, NewShipBuild, ShipBuild, ShipOffer } from '../types/outfitting.types'
import { useEngineeringPlanStore } from './engineeringPlan.store'
import { useShipComparisonStore } from './shipComparison.store'

// Vaisseaux du jeu et projets du commandant.
export const useShipBuildsStore = defineStore('eliteShipBuilds', () => {
  const offers = ref<ShipOffer[]>([])
  const builds = ref<ShipBuild[]>([])

  const byName = (list: ShipBuild[]) => [...list].sort((a, b) => a.name.localeCompare(b.name, 'fr'))

  async function load() {
    const [offerResponse, buildResponse] = await Promise.all([outfittingFetch.fetchShipOffers(), outfittingFetch.fetchShipBuilds()])
    offers.value = offerResponse.data
    builds.value = byName(buildResponse.data)
  }

  // L'API a mis la wishlist à jour avec le projet ; une relecture ratée ne doit pas passer pour un enregistrement raté.
  async function reloadWishlist() {
    try {
      await useEngineeringPlanStore().loadWishlist()
    } catch {
      toast.error('Wishlist non relue : recharge la page')
    }
  }

  async function add(build: NewShipBuild): Promise<ShipBuild> {
    const { data } = await outfittingFetch.addShipBuild(build)
    builds.value = byName([...builds.value, data])
    await reloadWishlist()
    return data
  }

  async function update(buildId: number, name: string, modules: BuildModule[]): Promise<ShipBuild> {
    const { data } = await outfittingFetch.updateShipBuild(buildId, name, modules)
    builds.value = byName(builds.value.map(build => build.id === buildId ? data : build))
    await reloadWishlist()
    return data
  }

  // Les lignes de wishlist du projet partent avec lui.
  async function remove(buildId: number) {
    await outfittingFetch.deleteShipBuild(buildId)
    builds.value = builds.value.filter(build => build.id !== buildId)
    useShipComparisonStore().remove({ kind: 'builds', id: String(buildId) })
    await reloadWishlist()
  }

  // Compte déconnecté.
  function clear() {
    builds.value = []
  }

  return { offers, builds, load, add, update, remove, clear }
})
