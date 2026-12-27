import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it, vi } from 'vitest'

vi.hoisted(() => vi.stubGlobal('localStorage', { getItem: () => null, setItem: () => undefined, removeItem: () => undefined }))
vi.mock('@/services/axiosInstance', () => ({ clientCore: { get: vi.fn(), post: vi.fn(), patch: vi.fn() } }))

import { clientCore } from '@/services/axiosInstance'
import { useWeightLogsStore } from '../weightLogs/store/weightLogs.store'
import { HEALTH_AI_TOOLS } from './healthAiTools'

const call = (name: string, args: object = {}): Promise<any> => HEALTH_AI_TOOLS.tools.find(tool => tool.name === name)!.run(args)

describe('outils IA Health', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
    vi.clearAllMocks()
    vi.mocked(clientCore.get).mockResolvedValue({ data: [
      { id: 2, weight: 81, logDate: new Date(2026, 11, 27, 8).toISOString(), notes: null, waistCm: 95.5 },
      { id: 1, weight: 82, logDate: new Date(2026, 11, 26, 23, 59).toISOString(), notes: null, waistCm: null },
    ] })
  })

  it('filtre par jour local, dernier jour inclus, et garde la moyenne de toutes les pesées', async () => {
    expect(await call('health_weight_logs', { to: '2026-12-26' })).toMatchObject({ total: 1, weightLogs: [{ weightKg: 82 }] })
    expect(await call('health_weight_logs', { from: '2026-12-27' })).toMatchObject({ total: 1, weightLogs: [{ weightKg: 81, average7DaysKg: 81.5, waistCm: 95.5 }] })
  })

  it('ajoute par le store, pour que la page reste à jour', async () => {
    await call('health_add_weight_log', { weightKg: 80.5 })
    expect(clientCore.post).toHaveBeenCalledWith('/weight-logs', { weight: 80.5, waistCm: null, logDate: undefined })
    expect(useWeightLogsStore().weightLogs).toHaveLength(2)
  })

  it('note plusieurs repas, ou aucun si une date est fausse', async () => {
    const meal = { date: '2026-12-26', moment: 'soir', description: ' Raclette ' }
    await expect(call('health_add_meals', { meals: [meal, { ...meal, date: '2026-02-31' }] })).rejects.toThrow('Date invalide')
    expect(clientCore.post).not.toHaveBeenCalled()

    await call('health_add_meals', { meals: [meal] })
    expect(clientCore.post).toHaveBeenCalledWith('/meals', { eatenOn: '2026-12-26', moment: 'SOIR', description: 'Raclette' })
  })

  it("demande explicitement l'effacement du tour de taille", async () => {
    await useWeightLogsStore().update(2, { weight: 81, waistCm: null })
    expect(clientCore.patch).toHaveBeenCalledWith('/weight-logs/2', { weight: 81, waistCm: null, clearWaist: true })
  })
})
