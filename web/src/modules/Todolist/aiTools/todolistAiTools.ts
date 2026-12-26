import type { AiTool, AiToolModule } from '@/modules/Core/AiTools/aiTools.types'
import { LIST_AI_TOOLS } from './list.aiTools'
import { TASK_AI_TOOLS } from './task.aiTools'

// Un refus de l'API est rendu avec son message, qui dit quoi corriger.
function todolistTool(tool: AiTool): AiTool {
  return {
    ...tool,
    run: async (args: object) => {
      try {
        return await tool.run(args)
      } catch (error: any) {
        const message = error?.response?.data?.message
        if (!message) throw error
        throw new Error(message)
      }
    },
  }
}

export const TODOLIST_AI_TOOLS: AiToolModule = {
  code: 'todolist',
  tools: [...LIST_AI_TOOLS, ...TASK_AI_TOOLS].map(todolistTool),
  pages: [{ name: 'todolist', description: 'listes de tâches.', route: 'todolist' }],
}
