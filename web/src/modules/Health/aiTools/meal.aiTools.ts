import type { AiTool } from '@/modules/Core/AiTools/aiTools.types'
import { fetchMeals } from '../meals/fetch/meals.fetch'
import { useMealsStore } from '../meals/store/meals.store'
import type { MealMoment } from '../meals/types/meals.types'
import { MAX_DESCRIPTION_LENGTH, MOMENT_LABELS } from '../meals/utils/meals.utils'
import { DATE, DEFAULT_LIMIT, PERIOD, requireDay } from './period'

type MomentName = 'midi' | 'soir' | 'autre'

const MOMENT_CODES: Record<MomentName, MealMoment> = { midi: 'MIDI', soir: 'SOIR', autre: 'AUTRE' }

export const MEAL_AI_TOOLS: AiTool[] = [
  {
    name: 'health_meals',
    title: 'Mes repas',
    description: "Repas notés par l'utilisateur en texte libre, du plus récent au plus ancien. À rapprocher du poids avec health_weight_logs.",
    readOnly: true,
    inputSchema: { type: 'object', properties: PERIOD, additionalProperties: false },
    run: async (args: { from?: string; to?: string; limit?: number }) => {
      const found = (await fetchMeals()).filter(meal => (!args.from || meal.eatenOn >= args.from) && (!args.to || meal.eatenOn <= args.to))
      return {
        total: found.length,
        meals: found.slice(0, args.limit ?? DEFAULT_LIMIT).map(meal => ({ date: meal.eatenOn, moment: MOMENT_LABELS[meal.moment], description: meal.description })),
      }
    },
  },
  {
    name: 'health_add_meals',
    title: 'Noter des repas',
    description: 'Note un ou plusieurs repas, par exemple tout un week-end.',
    readOnly: false,
    inputSchema: {
      type: 'object',
      properties: {
        meals: {
          type: 'array',
          minItems: 1,
          maxItems: 30,
          items: {
            type: 'object',
            properties: {
              date: { ...DATE, description: 'Jour du repas, comme 2026-12-27.' },
              moment: { type: 'string', enum: Object.keys(MOMENT_CODES) },
              description: { type: 'string', minLength: 1, maxLength: MAX_DESCRIPTION_LENGTH, description: 'Ce qui a été mangé.' },
            },
            required: ['date', 'moment', 'description'],
            additionalProperties: false,
          },
        },
      },
      required: ['meals'],
      additionalProperties: false,
    },
    run: async (args: { meals: { date: string; moment: MomentName; description: string }[] }) => {
      // Tout est vérifié avant d'écrire : un seul repas faux et rien n'est noté.
      const inputs = args.meals.map(meal => {
        if (!meal.description.trim()) throw new Error(`Repas vide le ${meal.date}.`)
        return { eatenOn: requireDay(meal.date), moment: MOMENT_CODES[meal.moment], description: meal.description.trim() }
      })
      await useMealsStore().create(inputs)
      return { done: 'Repas notés', count: inputs.length }
    },
  },
]
