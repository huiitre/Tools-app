import type { Router } from 'vue-router'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { RoleCode } from '@/modules/Auth/types/auth.types'
import toast from '@/services/toast'
import type { AiTool, AiToolDescription, AiToolModule } from './aiTools.types'
import { showPageTool } from './showPageTool'

// Outils des modules ouverts à l'utilisateur. Il ne connaît aucun outil : chaque module apporte les siens.
export class AiToolDispatcher {
  constructor(private readonly modules: AiToolModule[], private readonly router: Router) {}

  list(): AiToolDescription[] {
    return this.allowedTools().map(({ name, title, description, readOnly, inputSchema }) => ({ name, title, description, readOnly, inputSchema }))
  }

  async call(name: string, args: object): Promise<unknown> {
    const tool = this.allowedTools().find(candidate => candidate.name === name)
    if (!tool) throw new Error(`Outil inconnu : ${name}.`)
    const answer = await tool.run(args)
    // L'utilisateur voit toujours ce qu'un assistant change.
    if (!tool.readOnly) toast.info(`Assistant IA : ${tool.title}`)
    return answer
  }

  private allowedTools(): AiTool[] {
    const auth = useAuthStore()
    const allowed = this.modules.filter(module => auth.hasModuleAccess(module.code, RoleCode.READ_ONLY))
    const pages = allowed.flatMap(module => module.pages)
    const tools = allowed.flatMap(module => module.tools)
    return pages.length > 0 ? [...tools, showPageTool(pages, this.router)] : tools
  }
}
