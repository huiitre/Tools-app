import type { AiTool } from '@/modules/Core/AiTools/aiTools.types'
import { fetchTodolists, fetchTodos } from '../fetch/todolist.fetch'
import type { TodolistPatch } from '../types/todolist.types'
import { groupTodolists, nextListColor, progress } from '../utils/todolist.utils'
import { findEntry, findEntryToDelete, findModuleCode, freshStore, moduleName, requireName } from './entries'

export const LIST_NAME = { type: 'string', minLength: 1, maxLength: 255, description: 'Nom de la liste, ou son id (« #12 »).' }
const NEW_NAME = { type: 'string', minLength: 1, maxLength: 255 }
const COLOR = { type: 'string', pattern: '^#[A-Fa-f0-9]{6}$', description: 'Couleur, comme #3B82F6.' }
const MODULE = { type: 'string', minLength: 1, maxLength: 100, description: "Module de Tools dont l'en-tête montre la liste, par son nom (« Elite Dangerous »)." }

export const LIST_AI_TOOLS: AiTool[] = [
  {
    name: 'todolist_lists',
    title: 'Mes listes de tâches',
    description: "Listes de tâches (to-do lists) de l'utilisateur, avec leur module lié et leur nombre de tâches faites et au total. Pour les tâches : todolist_tasks.",
    readOnly: true,
    inputSchema: { type: 'object', properties: {}, additionalProperties: false },
    run: async () => {
      const { favorites, others, archived } = groupTodolists(await fetchTodolists())
      return {
        lists: await Promise.all([...favorites, ...others, ...archived].map(async list => {
          const { done, total } = progress(await fetchTodos(list.id))
          return { id: `#${list.id}`, name: list.name, favorite: list.favorite, archived: !list.active, module: moduleName(list.moduleCode), color: list.colorHex, done, total }
        })),
      }
    },
  },
  {
    name: 'todolist_create_list',
    title: 'Créer une liste de tâches',
    description: 'Crée une liste de tâches vide. Pour la remplir ensuite : todolist_add_tasks.',
    readOnly: false,
    inputSchema: {
      type: 'object',
      properties: { name: { ...NEW_NAME, description: 'Nom de la liste, pas encore utilisé.' }, color: COLOR, favorite: { type: 'boolean' }, module: MODULE },
      required: ['name'],
      additionalProperties: false,
    },
    run: async (args: { name: string; color?: string; favorite?: boolean; module?: string }) => {
      const name = requireName(args.name)
      const moduleCode = args.module ? findModuleCode(args.module) ?? undefined : undefined
      const store = await freshStore()
      if (store.todolists.some(list => list.name === name)) throw new Error(`La liste « ${name} » existe déjà.`)
      const created = await store.createList(name, args.color ?? nextListColor(store.todolists), false, moduleCode)
      if (!created) throw new Error('Liste créée mais introuvable ensuite : vérifie avec todolist_lists.')
      if (args.favorite) await store.updateList(created.id, { favorite: true })
      return { done: 'Liste créée', id: `#${created.id}`, name }
    },
  },
  {
    name: 'todolist_update_list',
    title: 'Modifier une liste de tâches',
    description: 'Renomme une liste de tâches, change sa couleur, la lie à un module, la met en favorite, l\'archive ou la restaure. Un champ absent ne change pas.',
    readOnly: false,
    inputSchema: {
      type: 'object',
      properties: {
        list: LIST_NAME,
        name: { ...NEW_NAME, description: 'Nouveau nom.' },
        color: COLOR,
        module: { ...MODULE, description: `${MODULE.description} « aucun » retire le lien.` },
        favorite: { type: 'boolean', description: 'Impossible sur une liste archivée.' },
        archived: { type: 'boolean', description: 'true : archiver ; false : restaurer.' },
      },
      required: ['list'],
      minProperties: 2,
      additionalProperties: false,
    },
    run: async (args: { list: string; name?: string; color?: string; module?: string; favorite?: boolean; archived?: boolean }) => {
      const store = await freshStore()
      const list = findEntry(store.todolists, args.list, 'Liste')
      const patch: TodolistPatch = {}
      if (args.name !== undefined) patch.name = requireName(args.name)
      if (args.color !== undefined) patch.colorHex = args.color
      if (args.module !== undefined) patch.moduleCode = findModuleCode(args.module)
      if (args.favorite !== undefined) patch.favorite = args.favorite
      if (args.archived !== undefined) patch.active = !args.archived
      // Une liste archivée ne peut pas rester favorite.
      if (args.archived && args.favorite === undefined) patch.favorite = false
      await store.updateList(list.id, patch)
      return { done: 'Liste modifiée', id: `#${list.id}`, name: patch.name ?? list.name }
    },
  },
  {
    name: 'todolist_delete_list',
    title: 'Supprimer une liste de tâches',
    description: "Supprime définitivement une liste et toutes ses tâches. Seulement si l'utilisateur l'a demandé pour cette liste ; pour la ranger sans la perdre : todolist_update_list avec archived.",
    readOnly: false,
    inputSchema: {
      type: 'object',
      properties: { list: { ...LIST_NAME, description: 'Nom complet de la liste, ou son id (« #12 »).' } },
      required: ['list'],
      additionalProperties: false,
    },
    run: async (args: { list: string }) => {
      const store = await freshStore()
      const list = findEntryToDelete(store.todolists, args.list, 'Liste')
      const deletedTasks = store.todosOf(list.id).length
      await store.removeList(list.id)
      return { done: 'Liste supprimée', name: list.name, deletedTasks }
    },
  },
]
