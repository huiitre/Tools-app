import type { AiToolModule } from '@/modules/Core/AiTools/aiTools.types'
import { LIST_AI_TOOLS } from './list.aiTools'
import { TASK_AI_TOOLS } from './task.aiTools'

export const TODOLIST_AI_TOOLS: AiToolModule = {
  code: 'todolist',
  tools: [...LIST_AI_TOOLS, ...TASK_AI_TOOLS],
  pages: [{ name: 'todolist', description: 'listes de tâches.', route: 'todolist' }],
}
