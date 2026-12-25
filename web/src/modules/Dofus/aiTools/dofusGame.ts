import type { AiTool } from '@/modules/Core/AiTools/aiTools.types'
import { useDofusStore } from '@/modules/Dofus/dofus.store'
import { useFetchGameServers, useFetchGameVersions } from '@/modules/Dofus/game/fetch/game.fetch'
import { useDofusConfigStore } from '@/modules/Dofus/preferences/preferences.store'

// Jeu et serveur choisis en haut de Tools : tous les appels Dofus portent dessus.
export interface SelectedGame {
  game: string
  server: string
  retro: boolean
}

// Rien n'est encore chargé si aucune page Dofus n'a été ouverte.
export async function selectedGame(): Promise<SelectedGame> {
  const dofus = useDofusStore()
  useDofusConfigStore().hydrateFromStorage()
  if (dofus.currentGameVersionId === null) dofus.hydrateFromStorage()
  if (dofus.gameVersions.length === 0) dofus.setGameVersions((await useFetchGameVersions()).data)
  const version = dofus.currentGameVersion
  if (!version) throw new Error('Aucun jeu choisi : ouvre une page Dofus dans Tools et choisis le jeu en haut.')
  if (dofus.gameServers.length === 0) dofus.setGameServers((await useFetchGameServers()).data)
  return { game: version.name, server: dofus.currentGameServer?.name ?? 'aucun', retro: version.code === 'retro' }
}

// Outil Dofus : le jeu et le serveur sont rappelés dans chaque réponse et chaque erreur.
export function dofusTool(tool: AiTool): AiTool {
  return {
    ...tool,
    run: async (args: object) => {
      const { game, server } = await selectedGame()
      try {
        return { game, server, ...(await tool.run(args) as object) }
      } catch (error) {
        const message = error instanceof Error && error.message ? error.message : 'Erreur inconnue'
        throw new Error(`${message} (jeu choisi dans Tools : ${game}, serveur ${server})`)
      }
    },
  }
}
