import type { AiToolModule } from '@/modules/Core/AiTools/aiTools.types'
import { MEAL_AI_TOOLS } from './meal.aiTools'
import { WEIGHT_LOG_AI_TOOLS } from './weightLog.aiTools'

export const HEALTH_AI_TOOLS: AiToolModule = {
  code: 'health',
  tools: [...WEIGHT_LOG_AI_TOOLS, ...MEAL_AI_TOOLS],
  pages: [
    { name: 'health_weight', description: "saisie d'une pesée.", route: 'health_weight' },
    { name: 'health_meals', description: "saisie d'un repas.", route: 'health_meals' },
    { name: 'health_tracking', description: 'suivi du poids : graphique, calendrier avec les repas, liste.', route: 'health_tracking' },
  ],
}
