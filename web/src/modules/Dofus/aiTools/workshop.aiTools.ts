import { findByName, matchByName } from '@/modules/Core/AiTools/aiToolNames'
import type { AiTool } from '@/modules/Core/AiTools/aiTools.types'
import { useItemPrices } from '@/modules/Dofus/almanax/composables/useItemPrices'
import { useFetchWorkshopDetail, useFetchWorkshops } from '@/modules/Dofus/workshop/fetch/workshop.fetch'
import { useAddItemsToWorkshop, useUpdateIngredientQuantityObtained, useUpdateWorkshopItemQuantity } from '@/modules/Dofus/workshop/fetch/workshopItem.fetch'
import { useWorkshopStore } from '@/modules/Dofus/workshop/store/workshop.store'
import { useWorkshopDetailStore } from '@/modules/Dofus/workshop/store/workshopDetail.store'
import type { Workshop, WorkshopItem, WorkshopItemIngredient } from '@/modules/Dofus/workshop/types/workshop.types'
import { spreadObtained } from '@/modules/Dofus/workshop/utils/spreadObtained'
import { workshopCardStats } from '@/modules/Dofus/workshop/utils/workshopCard'
import { baseIngredients, isComplete, mixedCost } from '@/modules/Dofus/workshop/utils/workshopCost'
import { summarizeWorkshop } from '@/modules/Dofus/workshop/utils/workshopSummary'
import { findItem, knownPrice, priceMode, priceOf, zonesView } from './items'

const LISTED_WITHOUT_PRICE = 10

const WORKSHOP_NAME = { type: 'string', minLength: 1, maxLength: 100, description: "Nom de l'atelier." }

async function fetchWorkshops(): Promise<Workshop[]> {
  return (await useFetchWorkshops()).data
}

export async function findWorkshop(name: string): Promise<Workshop> {
  return findByName(await fetchWorkshops(), name, 'Atelier', workshop => [workshop.name])
}

// Lu par l'API sans son identifiant : repris de la liste.
async function fetchDetail(name: string): Promise<Workshop> {
  const { id } = await findWorkshop(name)
  const { data } = await useFetchWorkshopDetail(id)
  return { ...data, id }
}

async function loadPrices(items: WorkshopItem[]) {
  await useItemPrices().refreshRecursive([...new Set(items.flatMap(item => [item.item.id, ...item.ingredients.map(ingredient => ingredient.item.id)]))])
}

// Atelier complet, zones comprises, avec ses prix à jour ; la page ouverte n'est pas touchée.
export async function readWorkshop(name: string): Promise<Workshop> {
  const workshop = await fetchDetail(name)
  await loadPrices(workshop.items)
  return workshop
}

// Comptés 0 dans les coûts, qui sont alors trop bas.
function withoutPrice(items: WorkshopItem[]): string[] {
  const priced = items.flatMap(item => [item.item, ...baseIngredients(item.ingredients).map(entry => entry.item)])
  return [...new Set(priced.filter(item => priceOf(item.id) === 0).map(item => item.name))]
}

function ingredientsView(ingredients: WorkshopItemIngredient[], parentId: number | null): object[] {
  return ingredients.filter(ingredient => (ingredient.parentIngredientId ?? null) === parentId).map(ingredient => {
    const parts = ingredientsView(ingredients, ingredient.id)
    // parts : ingrédient que l'utilisateur fabrique lui-même, ses propres ingrédients sont à réunir.
    return { name: ingredient.item.name, required: ingredient.quantityRequired, obtained: ingredient.quantityObtained, parts: parts.length > 0 ? parts : undefined }
  })
}

// Les cartes de la liste portent les mêmes chiffres que l'atelier.
async function refreshList() {
  const store = useWorkshopStore()
  if (store.workshops.length > 0) await store.fetchWorkshops()
}

export const WORKSHOP_AI_TOOLS: AiTool[] = [
  {
    name: 'dofus_workshops',
    title: 'Mes ateliers',
    description: "Ateliers Dofus de l'utilisateur (listes d'objets à fabriquer) : avancement, coût le moins cher et ce qu'il reste à payer, en kamas. withoutPrice : objets et ressources sans prix connu, comptés 0, donc coûts trop bas.",
    readOnly: true,
    inputSchema: {
      type: 'object',
      properties: {
        search: { type: 'string', minLength: 1, description: 'Mots du nom, d\'un tag, d\'une classe ou d\'un métier.' },
        archived: { type: 'boolean', description: 'Ateliers archivés au lieu des actifs. alsoArchived / alsoActive : combien correspondent aussi de l\'autre côté.' },
      },
      additionalProperties: false,
    },
    run: async (args: { search?: string; archived?: boolean }) => {
      const labels = (workshop: Workshop) => [workshop.name, ...[...workshop.tags, ...workshop.breeds, ...workshop.jobs].map(entry => entry.name)]
      const all = await fetchWorkshops()
      const found = args.search ? matchByName(all, args.search, workshop => [labels(workshop).join(' ')]) : all
      const workshops = found.filter(workshop => workshop.active !== (args.archived ?? false))
      const others = found.length - workshops.length
      await loadPrices(workshops.flatMap(workshop => workshop.items))
      return {
        priceMode: priceMode(),
        // Atelier cherché mais rangé de l'autre côté : l'IA doit pouvoir le dire.
        ...(args.archived ? { alsoActive: others } : { alsoArchived: others }),
        workshops: workshops.map(workshop => {
          const stats = workshopCardStats(workshop.items, priceOf)
          const { totalResources, totalComplete } = summarizeWorkshop(workshop.items, priceOf, [])
          return {
            name: workshop.name, pinned: workshop.pinned, tags: workshop.tags.map(tag => tag.name), breeds: workshop.breeds.map(breed => breed.name),
            jobs: workshop.jobs.map(job => job.name), items: stats.itemCount, minLevel: stats.minLevel, maxLevel: stats.maxLevel,
            resourcesComplete: totalComplete, resources: totalResources, cheapestCost: Math.round(stats.total), remainingCost: Math.round(stats.adjusted),
            withoutPrice: withoutPrice(workshop.items).length,
          }
        }),
      }
    },
  },
  {
    name: 'dofus_workshop',
    title: "Détail d'un atelier",
    description: "Objets d'un atelier Dofus et coûts en kamas : tout acheter, tout fabriquer, ou le moins cher des deux objet par objet. withoutPrice : objets et ressources sans prix connu, comptés 0, donc coûts trop bas. Avec item : aussi les ingrédients de cet objet. Pour ce qui manque : dofus_workshop_missing.",
    readOnly: true,
    inputSchema: {
      type: 'object',
      properties: { workshop: WORKSHOP_NAME, item: { type: 'string', minLength: 1, description: "Objet de l'atelier dont on veut les ingrédients." } },
      required: ['workshop'],
      additionalProperties: false,
    },
    run: async (args: { workshop: string; item?: string }) => {
      const workshop = await readWorkshop(args.workshop)
      const summary = summarizeWorkshop(workshop.items, priceOf, [])
      const detailed = args.item ? findByName(workshop.items, args.item, "Objet de l'atelier", item => [item.item.name]) : null
      const unpriced = withoutPrice(workshop.items)
      return {
        workshop: workshop.name,
        priceMode: priceMode(),
        resourcesComplete: summary.totalComplete,
        resources: summary.totalResources,
        costFromScratch: { buyAll: Math.round(summary.buyItemsCost), craftAll: Math.round(summary.craftCost), cheapest: Math.round(summary.mixedCost) },
        costRemaining: { buyAll: Math.round(summary.buyItemsRemaining), craftAll: Math.round(summary.craftAdjusted), cheapest: Math.round(summary.mixedAdjusted) },
        withoutPrice: unpriced.length,
        withoutPriceNames: unpriced.slice(0, LISTED_WITHOUT_PRICE),
        items: (detailed ? [detailed] : workshop.items).map(item => {
          const cheapest = mixedCost(item, priceOf).adjusted
          return {
            name: item.item.name, level: item.item.level, type: item.item.type?.name, quantity: item.quantity, complete: isComplete(item.ingredients),
            cheapest: cheapest.strategy, remainingCost: Math.round(cheapest.cost), ingredients: detailed ? ingredientsView(item.ingredients, null) : undefined,
          }
        }),
      }
    },
  },
  {
    name: 'dofus_workshop_missing',
    title: "Ce qui manque à un atelier",
    description: "Ressources qui manquent pour finir un atelier Dofus, groupées par zone où les obtenir, avec monstres et prix. « Zone inconnue » : à récolter, acheter ou fabriquer.",
    readOnly: true,
    inputSchema: {
      type: 'object',
      properties: { workshop: WORKSHOP_NAME, zone: { type: 'string', minLength: 1, description: 'Limiter à une zone.' } },
      required: ['workshop'],
      additionalProperties: false,
    },
    run: async (args: { workshop: string; zone?: string }) => {
      const workshop = await readWorkshop(args.workshop)
      const zones = summarizeWorkshop(workshop.items, priceOf, []).zones
        .map(zone => ({ ...zone, resources: zone.resources.filter(resource => resource.remainingToBuy > 0) }))
        .filter(zone => zone.resources.length > 0)
      const wanted = args.zone ? [findByName(zones, args.zone, 'Zone', zone => [zone.name])] : zones
      return {
        workshop: workshop.name,
        priceMode: priceMode(),
        zones: wanted.map(zone => ({
          zone: zone.name,
          percentDone: zone.percent,
          resources: zone.resources.map(resource => ({
            name: resource.item.name, missing: resource.remainingToBuy, required: resource.quantityRequired, unitPrice: knownPrice(priceOf(resource.item.id)),
            // Le détail des monstres seulement pour une zone demandée : la réponse reste courte.
            where: args.zone ? zonesView(resource.item) : undefined,
            usedIn: args.zone ? resource.usedIn.map(item => item.item.name) : undefined,
          })),
        })),
      }
    },
  },
  {
    name: 'dofus_create_workshop',
    title: 'Créer un atelier',
    description: "Crée un atelier Dofus avec les objets à fabriquer et leurs quantités. Pour le montrer ensuite : tools_show_page, page dofus_workshops.",
    readOnly: false,
    inputSchema: {
      type: 'object',
      properties: {
        name: { type: 'string', minLength: 1, maxLength: 30, description: "Nom de l'atelier, pas encore utilisé." },
        items: {
          type: 'array',
          minItems: 1,
          maxItems: 50,
          description: 'Objets à fabriquer ; ils doivent avoir une recette.',
          items: {
            type: 'object',
            properties: {
              name: { type: 'string', minLength: 1, description: "Nom de l'objet, ou son id." },
              quantity: { type: 'integer', minimum: 1, maximum: 10000, description: '1 par défaut.' },
            },
            required: ['name'],
            additionalProperties: false,
          },
        },
      },
      required: ['name', 'items'],
      additionalProperties: false,
    },
    run: async (args: { name: string; items: { name: string; quantity?: number }[] }) => {
      const name = args.name.trim()
      if (!name) throw new Error("Donne un nom à l'atelier.")
      // Tous les objets sont reconnus avant de créer quoi que ce soit.
      const quantities = new Map<number, number>()
      const names = new Map<number, string>()
      for (const wanted of args.items) {
        const item = await findItem(wanted.name, true)
        if (quantities.has(item.id)) throw new Error(`${item.name} est demandé deux fois : regroupe les quantités.`)
        quantities.set(item.id, wanted.quantity ?? 1)
        names.set(item.id, item.name)
      }

      const { id }: Workshop = await useWorkshopStore().createWorkshop(name)
      try {
        const added = await useAddItemsToWorkshop(id, [...quantities.keys()])
        for (const line of added) {
          const quantity = quantities.get(line.item.id) ?? 1
          if (quantity !== 1) await useUpdateWorkshopItemQuantity(id, line.id, quantity)
        }
      } catch (error) {
        throw new Error(`Atelier « ${name} » créé mais incomplet : ${error instanceof Error ? error.message : 'erreur inconnue'}. À compléter ou supprimer dans Tools.`)
      } finally {
        await refreshList()
      }
      return { done: 'Atelier créé', workshop: name, items: [...quantities].map(([itemId, quantity]) => ({ name: names.get(itemId), quantity })) }
    },
  },
  {
    name: 'dofus_set_obtained',
    title: 'Noter des ressources obtenues',
    description: "Note combien de chaque ressource l'utilisateur possède pour un atelier Dofus. Réparti entre les objets qui l'utilisent, plafonné au besoin.",
    readOnly: false,
    inputSchema: {
      type: 'object',
      properties: {
        workshop: WORKSHOP_NAME,
        mode: { type: 'string', enum: ['total', 'add'], description: "total : quantity est tout ce qu'il possède. add : quantity s'ajoute à ce qui est déjà noté." },
        resources: {
          type: 'array',
          minItems: 1,
          maxItems: 50,
          items: {
            type: 'object',
            properties: { name: { type: 'string', minLength: 1, description: 'Nom de la ressource.' }, quantity: { type: 'integer', minimum: 0, maximum: 1000000 } },
            required: ['name', 'quantity'],
            additionalProperties: false,
          },
        },
      },
      required: ['workshop', 'mode', 'resources'],
      additionalProperties: false,
    },
    run: async (args: { workshop: string; mode: 'total' | 'add'; resources: { name: string; quantity: number }[] }) => {
      const workshop = await fetchDetail(args.workshop)
      const bases = workshop.items.flatMap(item => baseIngredients(item.ingredients))
      const resources = [...new Map(bases.map(entry => [entry.item.id, entry.item])).values()]
      const results = args.resources.map(({ name, quantity }) => {
        const item = findByName(resources, name, "Ressource de l'atelier", resource => [resource.name])
        const before = bases.filter(entry => entry.item.id === item.id).reduce((sum, entry) => sum + entry.quantityObtained, 0)
        return { item, before, spread: spreadObtained(workshop.items, item.id, args.mode === 'add' ? before + quantity : quantity) }
      })
      if (new Set(results.map(result => result.item.id)).size < results.length) throw new Error('Une ressource est donnée deux fois : regroupe les quantités.')

      const changes = results.flatMap(result => result.spread.changes)
      const opened = useWorkshopDetailStore()
      // Atelier à l'écran : son store relit la page.
      if (opened.workshopId === workshop.id) await opened.setIngredientsQuantityObtained(changes)
      else await Promise.all(changes.map(change => useUpdateIngredientQuantityObtained(workshop.id, change.id, change.quantity)))
      await refreshList()
      return {
        done: 'Quantités notées',
        workshop: workshop.name,
        resources: results.map(({ item, before, spread }) => ({ name: item.name, before, now: spread.obtained, required: spread.required, missing: spread.required - spread.obtained })),
      }
    },
  },
]
