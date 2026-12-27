import { defineStore } from 'pinia'
import { ref } from 'vue'
import toast from '@/services/toast'
import { fetchGameItems } from '../fetch/gameItems.fetch'
import type { GameItem } from '../types/stock.types'

// Matériaux et marchandises du jeu, par symbole : nom, famille et grade.
export const useGameItemsStore = defineStore('eliteGameItems', () => {
  const items = ref<Map<string, GameItem>>(new Map())

  async function load() {
    try {
      const { data } = await fetchGameItems()
      items.value = new Map(data.map(item => [item.symbol, item]))
    } catch {
      toast.error('Erreur lors du chargement des noms de matériaux')
    }
  }

  return { items, load }
})
