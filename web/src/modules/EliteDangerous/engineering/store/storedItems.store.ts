import { defineStore } from 'pinia'
import { ref } from 'vue'
import toast from '@/services/toast'
import * as engineeringFetch from '../fetch/engineering.fetch'
import type { StoredItem } from '../types/engineering.types'

// Matériaux et marchandises du jeu, par symbole : nom, famille et grade de ce qui est à bord.
export const useStoredItemsStore = defineStore('eliteStoredItems', () => {
  const items = ref<Map<string, StoredItem>>(new Map())

  async function load() {
    try {
      const { data } = await engineeringFetch.fetchStoredItems()
      items.value = new Map(data.map(item => [item.symbol, item]))
    } catch {
      toast.error('Erreur lors du chargement des noms de matériaux')
    }
  }

  return { items, load }
})
