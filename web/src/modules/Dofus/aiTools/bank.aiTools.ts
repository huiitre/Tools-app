import { matchByName } from '@/modules/Core/AiTools/aiToolNames'
import type { AiTool } from '@/modules/Core/AiTools/aiTools.types'
import { useItemPrices } from '@/modules/Dofus/almanax/composables/useItemPrices'
import { useBankManagementStore } from '@/modules/Dofus/bankmanagement/bankmanagement.store'
import { bankValue } from '@/modules/Dofus/bankmanagement/bankValue'
import type { BankItem } from '@/modules/Dofus/bankmanagement/domain/BankItem'
import { summarizeWorkshop } from '@/modules/Dofus/workshop/utils/workshopSummary'
import { selectedGame } from './dofusGame'
import { knownPrice, priceOf } from './items'
import { readWorkshop } from './workshop.aiTools'

export async function requireRetro() {
  if (!(await selectedGame()).retro) throw new Error("La banque n'est lue que pour Dofus Retro.")
}

interface BankContent {
  items: BankItem[]
  readAt: string
}

// Jamais lue n'est pas vide : l'IA ne doit pas conclure que la banque ne contient rien.
async function readBank(): Promise<BankContent> {
  await requireRetro()
  const store = useBankManagementStore()
  await store.loadFromDB()
  if (!store.lastSync) throw new Error('Aucune banque enregistrée pour ce serveur : active sa capture dans Tools, puis ouvre ta banque en jeu.')
  return { items: store.items, readAt: new Date(store.lastSync).toISOString() }
}

export const BANK_AI_TOOLS: AiTool[] = [
  {
    name: 'dofus_bank',
    title: 'Ma banque',
    description: "Contenu de la banque Dofus Retro à sa dernière lecture (readAt), les objets de plus grande valeur d'abord, en kamas aux prix moyens. Dofus Retro seulement.",
    readOnly: true,
    inputSchema: {
      type: 'object',
      properties: {
        search: { type: 'string', minLength: 1, description: "Mots du nom ou du type d'objet." },
        count: { type: 'integer', minimum: 1, maximum: 100, description: "Nombre d'objets au plus, 30 par défaut." },
      },
      additionalProperties: false,
    },
    run: async (args: { search?: string; count?: number }) => {
      const { items, readAt } = await readBank()
      const average = (item: BankItem) => item.metadata ? useItemPrices().get(item.metadata.id)?.communityAveragePrice ?? 0 : 0
      const wanted = args.search ? matchByName(items, args.search, item => [`${item.metadata?.name ?? ''} ${item.metadata?.itemType.name ?? ''}`]) : items
      const value = bankValue(wanted, useItemPrices().get)
      return {
        readAt,
        stacks: wanted.length,
        totalValue: Math.round(value.totalValue),
        stacksWithoutPrice: value.withoutPrice,
        items: [...wanted].sort((a, b) => average(b) * b.quantity - average(a) * a.quantity).slice(0, args.count ?? 30).map(item => ({
          name: item.metadata?.name ?? `Objet inconnu ${item.assetId}`, type: item.metadata?.itemType.name, quantity: item.quantity, unitPrice: knownPrice(average(item)),
        })),
      }
    },
  },
  {
    name: 'dofus_workshop_from_bank',
    title: 'Banque et atelier',
    description: "Ce que la banque Dofus Retro contient déjà parmi les ressources qui manquent à un atelier. Ne note rien dans l'atelier : dofus_set_obtained le fait.",
    readOnly: true,
    inputSchema: {
      type: 'object',
      properties: { workshop: { type: 'string', minLength: 1, maxLength: 100, description: "Nom de l'atelier." } },
      required: ['workshop'],
      additionalProperties: false,
    },
    run: async (args: { workshop: string }) => {
      const { items, readAt } = await readBank()
      const inBank = new Map<number, number>()
      for (const item of items) if (item.metadata) inBank.set(item.metadata.id, (inBank.get(item.metadata.id) ?? 0) + item.quantity)
      const workshop = await readWorkshop(args.workshop)
      const missing = summarizeWorkshop(workshop.items, priceOf, []).resources.filter(resource => resource.remainingToBuy > 0)
      const found = missing.filter(resource => inBank.has(resource.item.id))
      return {
        workshop: workshop.name,
        readAt,
        missingResources: missing.length,
        inBank: found.map(resource => ({ name: resource.item.name, missing: resource.remainingToBuy, inBank: inBank.get(resource.item.id) })),
      }
    },
  },
]
