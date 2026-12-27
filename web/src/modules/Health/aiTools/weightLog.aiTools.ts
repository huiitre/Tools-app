import type { AiTool } from '@/modules/Core/AiTools/aiTools.types'
import { fetchWeightLogs } from '../weightLogs/fetch/weightLogs.fetch'
import { useWeightLogsStore } from '../weightLogs/store/weightLogs.store'
import { dayKey } from '../shared/utils/dates'
import { movingAverage, WAIST_LIMITS, WEIGHT_LIMITS } from '../weightLogs/utils/weightLogs.utils'
import { DEFAULT_LIMIT, PERIOD } from './period'

export const WEIGHT_LOG_AI_TOOLS: AiTool[] = [
  {
    name: 'health_weight_logs',
    title: 'Mes pesées',
    description: "Pesées de l'utilisateur, de la plus récente à la plus ancienne : poids en kg, moyenne sur 7 jours et tour de taille en cm s'il a été mesuré.",
    readOnly: true,
    inputSchema: { type: 'object', properties: PERIOD, additionalProperties: false },
    run: async (args: { from?: string; to?: string; limit?: number }) => {
      const weightLogs = await fetchWeightLogs()
      const averages = new Map(movingAverage(weightLogs).map(point => [point.time, point.value]))
      const found = weightLogs.filter(weightLog => {
        const day = dayKey(new Date(weightLog.logDate))
        return (!args.from || day >= args.from) && (!args.to || day <= args.to)
      })
      return {
        total: found.length,
        weightLogs: found.slice(0, args.limit ?? DEFAULT_LIMIT).map(weightLog => ({
          date: new Date(weightLog.logDate).toLocaleString('fr-FR'),
          weightKg: weightLog.weight,
          average7DaysKg: Math.round((averages.get(new Date(weightLog.logDate).getTime()) ?? weightLog.weight) * 100) / 100,
          waistCm: weightLog.waistCm ?? undefined,
          notes: weightLog.notes ?? undefined,
        })),
      }
    },
  },
  {
    name: 'health_add_weight_log',
    title: 'Ajouter une pesée',
    description: 'Enregistre une pesée. Sans date, elle est datée de maintenant.',
    readOnly: false,
    inputSchema: {
      type: 'object',
      properties: {
        weightKg: { type: 'number', minimum: WEIGHT_LIMITS.min, maximum: WEIGHT_LIMITS.max },
        waistCm: { type: 'number', minimum: WAIST_LIMITS.min, maximum: WAIST_LIMITS.max, description: 'Tour de taille, facultatif.' },
        date: { type: 'string', pattern: '^\\d{4}-\\d{2}-\\d{2}T\\d{2}:\\d{2}$', description: 'Date et heure locales, comme 2026-12-27T08:00.' },
      },
      required: ['weightKg'],
      additionalProperties: false,
    },
    run: async (args: { weightKg: number; waistCm?: number; date?: string }) => {
      const date = args.date ? new Date(args.date) : null
      if (date && Number.isNaN(date.getTime())) throw new Error(`Date invalide : ${args.date}.`)
      await useWeightLogsStore().create({ weight: args.weightKg, waistCm: args.waistCm ?? null, logDate: date?.toISOString() })
      return { done: 'Pesée enregistrée', weightKg: args.weightKg }
    },
  },
]
