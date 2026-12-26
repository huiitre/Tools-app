import type { AiTool } from '@/modules/Core/AiTools/aiTools.types'
import { fetchTodos } from '../fetch/todolist.fetch'
import type { TodoFilter, TodoPatch } from '../types/todolist.types'
import { reorderedTodos, visibleTodos } from '../utils/todolist.utils'
import { findEntry, findEntryToDelete, freshStore, PRIORITY_CODES, PRIORITY_NAMES, readList, requireDistinct, requireName, type PriorityName } from './entries'
import { LIST_NAME } from './list.aiTools'

const MAX_TASKS = 50
const TASK_REF = { type: 'string', minLength: 1, maxLength: 255, description: 'Nom de la tâche, ou son id (« #12 »).' }
const TASK_NAME = { type: 'string', minLength: 1, maxLength: 255 }
const DESCRIPTION = { type: 'string', maxLength: 20000, description: 'Description en Markdown ; elle remplace toute la description existante, un texte vide l\'efface.' }
const PRIORITY = { type: 'string', enum: Object.keys(PRIORITY_CODES) }

interface TaskInput {
  name: string
  description?: string
  priority?: PriorityName
}

interface TaskChange {
  task: string
  name?: string
  description?: string
  priority?: PriorityName
  completed?: boolean
}

export const TASK_AI_TOOLS: AiTool[] = [
  {
    name: 'todolist_tasks',
    title: "Tâches d'une liste",
    description: "Tâches d'une liste, dans l'ordre affiché, avec description et priorité.",
    readOnly: true,
    inputSchema: {
      type: 'object',
      properties: {
        list: LIST_NAME,
        show: { type: 'string', enum: ['open', 'done', 'all'], description: 'À faire (par défaut), terminées ou toutes.' },
        search: { type: 'string', minLength: 1, description: 'Texte du nom ou de la description.' },
      },
      required: ['list'],
      additionalProperties: false,
    },
    run: async (args: { list: string; show?: TodoFilter; search?: string }) => {
      const list = await readList(args.list)
      const todos = await fetchTodos(list.id)
      return {
        list: list.name,
        total: todos.length,
        tasks: visibleTodos(todos, args.show ?? 'open', 'manual', args.search ?? '').map(todo => ({
          id: `#${todo.id}`, name: todo.name, description: todo.description || undefined, priority: PRIORITY_NAMES[todo.priority], completed: todo.completed,
        })),
      }
    },
  },
  {
    name: 'todolist_add_tasks',
    title: 'Ajouter des tâches',
    description: "Ajoute des tâches à la fin d'une liste, dans l'ordre donné.",
    readOnly: false,
    inputSchema: {
      type: 'object',
      properties: {
        list: LIST_NAME,
        tasks: {
          type: 'array',
          minItems: 1,
          maxItems: MAX_TASKS,
          items: { type: 'object', properties: { name: TASK_NAME, description: DESCRIPTION, priority: { ...PRIORITY, description: 'normale par défaut.' } }, required: ['name'], additionalProperties: false },
        },
      },
      required: ['list', 'tasks'],
      additionalProperties: false,
    },
    run: async (args: { list: string; tasks: TaskInput[] }) => {
      const todos = args.tasks.map(task => ({ name: requireName(task.name), description: task.description, priority: task.priority && PRIORITY_CODES[task.priority] }))
      const store = await freshStore()
      const list = findEntry(store.todolists, args.list, 'Liste')
      const knownIds = new Set(store.todosOf(list.id).map(todo => todo.id))
      await store.addTodos(list.id, todos)
      const added = store.todosOf(list.id).filter(todo => !knownIds.has(todo.id))
      return { done: 'Tâches ajoutées', list: list.name, tasks: added.map(todo => ({ id: `#${todo.id}`, name: todo.name })) }
    },
  },
  {
    name: 'todolist_update_tasks',
    title: 'Modifier des tâches',
    description: "Modifie des tâches d'une liste : nom, description, priorité, cochée (completed: true) ou décochée (false). Un champ absent ne change pas.",
    readOnly: false,
    inputSchema: {
      type: 'object',
      properties: {
        list: LIST_NAME,
        tasks: {
          type: 'array',
          minItems: 1,
          maxItems: MAX_TASKS,
          items: {
            type: 'object',
            properties: { task: TASK_REF, name: { ...TASK_NAME, description: 'Nouveau nom.' }, description: DESCRIPTION, priority: PRIORITY, completed: { type: 'boolean' } },
            required: ['task'],
            minProperties: 2,
            additionalProperties: false,
          },
        },
      },
      required: ['list', 'tasks'],
      additionalProperties: false,
    },
    run: async (args: { list: string; tasks: TaskChange[] }) => {
      const store = await freshStore()
      const list = findEntry(store.todolists, args.list, 'Liste')
      // Toutes les tâches sont reconnues avant d'en modifier une.
      const changes = args.tasks.map(change => {
        const patch: TodoPatch = {}
        if (change.name !== undefined) patch.name = requireName(change.name)
        if (change.description !== undefined) patch.description = change.description
        if (change.priority !== undefined) patch.priority = PRIORITY_CODES[change.priority]
        if (change.completed !== undefined) patch.completed = change.completed
        return { todo: findEntry(store.todosOf(list.id), change.task, 'Tâche'), patch }
      })
      requireDistinct(changes.map(change => change.todo))
      for (const { todo, patch } of changes) await store.updateTodo(list.id, todo.id, patch)
      return { done: 'Tâches modifiées', list: list.name, tasks: changes.map(({ todo, patch }) => ({ id: `#${todo.id}`, name: patch.name ?? todo.name })) }
    },
  },
  {
    name: 'todolist_order_tasks',
    title: 'Réordonner des tâches',
    description: "Met les tâches à faire données en tête de liste, dans cet ordre ; les autres suivent sans changer d'ordre.",
    readOnly: false,
    inputSchema: {
      type: 'object',
      properties: { list: LIST_NAME, tasks: { type: 'array', minItems: 1, maxItems: 200, items: TASK_REF } },
      required: ['list', 'tasks'],
      additionalProperties: false,
    },
    run: async (args: { list: string; tasks: string[] }) => {
      const store = await freshStore()
      const list = findEntry(store.todolists, args.list, 'Liste')
      const todos = store.todosOf(list.id)
      const open = visibleTodos(todos, 'open', 'manual', '')
      const first = args.tasks.map(task => findEntry(open, task, 'Tâche à faire'))
      requireDistinct(first)
      const ordered = [...first, ...open.filter(todo => !first.includes(todo))]
      await store.applyTodoOrder(list.id, reorderedTodos(todos, ordered.map(todo => todo.id)))
      return { done: 'Ordre enregistré', list: list.name, tasks: ordered.map(todo => todo.name) }
    },
  },
  {
    name: 'todolist_delete_tasks',
    title: 'Supprimer des tâches',
    description: "Supprime définitivement des tâches d'une liste. Seulement si l'utilisateur l'a demandé ; pour une tâche faite, la cocher avec todolist_update_tasks.",
    readOnly: false,
    inputSchema: {
      type: 'object',
      properties: { list: LIST_NAME, tasks: { type: 'array', minItems: 1, maxItems: MAX_TASKS, items: { ...TASK_REF, description: 'Nom complet de la tâche, ou son id (« #12 »).' } } },
      required: ['list', 'tasks'],
      additionalProperties: false,
    },
    run: async (args: { list: string; tasks: string[] }) => {
      const store = await freshStore()
      const list = findEntry(store.todolists, args.list, 'Liste')
      const todos = args.tasks.map(task => findEntryToDelete(store.todosOf(list.id), task, 'Tâche'))
      requireDistinct(todos)
      for (const todo of todos) await store.removeTodo(list.id, todo.id)
      return { done: 'Tâches supprimées', list: list.name, tasks: todos.map(todo => todo.name) }
    },
  },
]
