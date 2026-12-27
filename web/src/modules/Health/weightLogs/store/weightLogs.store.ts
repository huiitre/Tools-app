import { defineStore } from 'pinia'
import { createWeightLog, deleteWeightLog, fetchWeightLogs, updateWeightLog } from '../fetch/weightLogs.fetch'
import type { WeightLog, WeightLogInput } from '../types/weightLogs.types'

// Seul propriétaire des pesées : dernière pesée, moyenne et calendrier s'en déduisent, jamais gardés à part.
export const useWeightLogsStore = defineStore('healthWeightLogs', {
  state: () => ({
    // De la plus récente à la plus ancienne.
    weightLogs: [] as WeightLog[],
    loaded: false,
    loading: false,
    error: null as string | null,
  }),

  getters: {
    latest: (state): WeightLog | null => state.weightLogs[0] ?? null,
  },

  actions: {
    async ensureLoaded() {
      if (this.loaded || this.loading) return
      await this.reload()
    },

    async reload() {
      this.loading = true
      this.error = null
      try {
        this.weightLogs = await fetchWeightLogs()
        this.loaded = true
      } catch {
        this.error = 'Impossible de charger tes pesées.'
      } finally {
        this.loading = false
      }
    },

    // Relue après chaque écriture : l'API attribue l'id et la date, et l'ordre peut changer.
    async create(input: WeightLogInput) {
      await createWeightLog(input)
      await this.reload()
    },

    async update(weightLogId: number, input: WeightLogInput) {
      await updateWeightLog(weightLogId, input)
      await this.reload()
    },

    async remove(weightLogId: number) {
      await deleteWeightLog(weightLogId)
      this.weightLogs = this.weightLogs.filter(weightLog => weightLog.id !== weightLogId)
    },
  },
})
