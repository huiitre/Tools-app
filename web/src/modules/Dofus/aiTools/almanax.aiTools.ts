import type { AiTool } from '@/modules/Core/AiTools/aiTools.types'
import { useAlmanaxStore } from '@/modules/Dofus/almanax/almanax.store'
import { knownPrice, priceMode, priceOf } from './items'

function isoDate(date: Date): string {
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`
}

export const ALMANAX_AI_TOOLS: AiTool[] = [
  {
    name: 'dofus_almanax',
    title: 'Almanax',
    description: "Almanax Dofus du jour et des jours suivants : bonus, offrande à apporter et son coût en kamas.",
    readOnly: true,
    inputSchema: {
      type: 'object',
      properties: { days: { type: 'integer', minimum: 1, maximum: 60, description: "Nombre de jours à partir d'aujourd'hui, 7 par défaut." } },
      additionalProperties: false,
    },
    run: async (args: { days?: number }) => {
      const store = useAlmanaxStore()
      if (store.almanaxList.length === 0) await store.fetch()
      const today = isoDate(new Date())
      const days = store.almanaxList.filter(day => day.date.slice(0, 10) >= today).sort((a, b) => a.date.localeCompare(b.date)).slice(0, args.days ?? 7)
      if (days.length === 0) throw new Error("Almanax pas encore chargé : réessaie.")
      return {
        priceMode: priceMode(),
        days: days.map(day => ({
          date: day.date.slice(0, 10),
          name: day.name,
          bonus: day.description.replace(/<[^>]+>/g, ''),
          offering: day.item && { name: day.item.name, quantity: day.quantity, cost: knownPrice(priceOf(day.item.id) * day.quantity) },
        })),
      }
    },
  },
]
