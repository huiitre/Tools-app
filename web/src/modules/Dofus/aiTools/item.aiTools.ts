import type { AiTool } from '@/modules/Core/AiTools/aiTools.types'
import { useItemPrices } from '@/modules/Dofus/almanax/composables/useItemPrices'
import { useFetchRecipeByItemId, useFetchSearch } from '@/modules/Dofus/catalogue/fetch/catalogue.fetch'
import { CataloguePageSize } from '@/modules/Dofus/catalogue/types/catalogue.types'
import type { Item } from '@/modules/Dofus/item/types/item.types'
import { findItem, knownPrice, priceMode, priceOf, zonesView } from './items'

const ITEM_NAME = { type: 'string', minLength: 2, maxLength: 200, description: "Nom de l'objet, ou son id si deux objets portent le même nom." }

export const ITEM_AI_TOOLS: AiTool[] = [
  {
    name: 'dofus_search_items',
    title: 'Chercher un objet',
    description: "Objets Dofus dont le nom contient un texte : niveau, type, prix unitaire et coût de craft en kamas. Pour les ingrédients : dofus_item_recipe.",
    readOnly: true,
    inputSchema: {
      type: 'object',
      properties: {
        search: { type: 'string', minLength: 2, maxLength: 100, description: "Partie du nom, telle qu'écrite dans le jeu, accents compris." },
        page: { type: 'integer', minimum: 1, description: 'Page de 20 objets, 1 par défaut.' },
      },
      required: ['search'],
      additionalProperties: false,
    },
    run: async (args: { search: string; page?: number }) => {
      const { data }: { data: { items: Item[]; total: number; page: number; nextPage: number | null } } =
        await useFetchSearch({ q: args.search.trim(), page: args.page ?? 1, pageSize: CataloguePageSize.S, sort: 'name', dir: 'ASC' })
      const prices = useItemPrices()
      await prices.refreshRecursive(data.items.map(item => item.id))
      return {
        total: data.total,
        page: data.page,
        nextPage: data.nextPage,
        priceMode: priceMode(),
        items: data.items.map(item => ({
          id: item.id, name: item.name, level: item.level, type: item.type?.name, price: knownPrice(priceOf(item.id)),
          craftCost: item.hasRecipe ? knownPrice(prices.get(item.id)?.craftCalculatedPrice) : undefined, hasRecipe: item.hasRecipe,
        })),
      }
    },
  },
  {
    name: 'dofus_item_recipe',
    title: "Recette d'un objet",
    description: "Ingrédients pour fabriquer un objet Dofus, avec prix, et où les obtenir (zones et monstres).",
    readOnly: true,
    inputSchema: { type: 'object', properties: { item: ITEM_NAME }, required: ['item'], additionalProperties: false },
    run: async (args: { item: string }) => {
      const item = await findItem(args.item, true)
      const { data: ingredients }: { data: Item[] } = await useFetchRecipeByItemId(item.id)
      const prices = useItemPrices()
      await prices.refreshRecursive([item.id, ...ingredients.map(ingredient => ingredient.id)])
      return {
        item: item.name,
        level: item.level,
        priceMode: priceMode(),
        price: knownPrice(priceOf(item.id)),
        craftCost: knownPrice(prices.get(item.id)?.craftCalculatedPrice),
        ingredients: ingredients.map(ingredient => ({
          name: ingredient.name, quantity: ingredient.quantity, price: knownPrice(priceOf(ingredient.id)), hasRecipe: ingredient.hasRecipe, zones: zonesView(ingredient),
        })),
      }
    },
  },
  {
    name: 'dofus_item_prices',
    title: "Prix d'objets",
    description: "Prix unitaires connus d'objets Dofus sur le serveur choisi, en kamas : celui de l'utilisateur, la moyenne et le dernier relevé, avec leur date. null : aucun prix connu.",
    readOnly: true,
    inputSchema: {
      type: 'object',
      properties: { items: { type: 'array', items: ITEM_NAME, minItems: 1, maxItems: 20, description: 'Objets voulus.' } },
      required: ['items'],
      additionalProperties: false,
    },
    run: async (args: { items: string[] }) => {
      const items = await Promise.all(args.items.map(name => findItem(name, false)))
      const prices = useItemPrices()
      await prices.refreshRecursive(items.map(item => item.id))
      return {
        prices: items.map(item => {
          const price = prices.get(item.id)
          return {
            name: item.name,
            mine: knownPrice(price?.userPrice), mineAt: price?.userPriceCreatedAt,
            average: knownPrice(price?.communityAveragePrice), averageAt: price?.communityAveragePriceCreatedAt,
            last: knownPrice(price?.lastUpdatedPrice), lastAt: price?.lastUpdatedPriceCreatedAt,
            craftCost: item.hasRecipe ? knownPrice(price?.craftCalculatedPrice) : undefined,
          }
        }),
      }
    },
  },
]
