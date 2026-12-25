import { watch } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { AiToolDispatcher } from './aiToolDispatcher'
import type { AiToolModule, McpRequest } from './aiTools.types'

// Répond aux demandes du serveur MCP de l'application, tant qu'un compte est connecté.
export function useAiToolServer(modules: AiToolModule[]) {
  const electron = window.electron
  if (!electron) return

  const auth = useAuthStore()
  const dispatcher = new AiToolDispatcher(modules, useRouter())

  async function answer(request: McpRequest) {
    try {
      const value = request.kind === 'list' ? dispatcher.list() : await dispatcher.call(request.name ?? '', request.args ?? {})
      // Copie simple : les objets réactifs de Vue ne passent pas d'un process à l'autre.
      electron?.replyMcp({ id: request.id, ok: true, value: JSON.parse(JSON.stringify(value)) })
    } catch (error) {
      electron?.replyMcp({ id: request.id, ok: false, message: error instanceof Error && error.message ? error.message : 'Erreur inconnue' })
    }
  }

  electron.onMcpRequest(answer)
  watch(() => auth.user?.id, userId => electron.setMcpReady(userId !== undefined), { immediate: true })
}
