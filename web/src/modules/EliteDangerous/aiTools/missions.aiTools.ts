import type { AiTool } from '@/modules/Core/AiTools/aiTools.types'
import { useMissionFilterStore } from '@/modules/EliteDangerous/missions/store/missionFilter.store'
import { useMissionsStore } from '@/modules/EliteDangerous/missions/store/missions.store'
import { sortMissions } from '@/modules/EliteDangerous/missions/utils/missionView'
import { requireJournal } from './requireJournal'

export const MISSION_AI_TOOLS: AiTool[] = [
  {
    name: 'elite_missions',
    title: 'Missions en cours',
    description: 'Missions en cours du commandant : destination, date limite, récompense, avancement (cibles abattues, marchandise réunie en soute), et si elles sont à rendre. À rendre puis plus urgentes d\'abord.',
    readOnly: true,
    inputSchema: { type: 'object', properties: {}, additionalProperties: false },
    run: async () => {
      requireJournal()
      const filter = useMissionFilterStore()
      const store = useMissionsStore()
      return {
        missions: sortMissions(store.missions).map(mission => ({
          title: mission.title,
          faction: mission.faction,
          destination: mission.destination,
          expiresAt: mission.expiresAt,
          reward: mission.reward,
          // destroyed null : le jeu ne permet pas de compter ce type de cible.
          targets: mission.targets,
          cargo: mission.cargo,
          progress: store.progress[mission.id]?.label ?? null,
          readyToTurnIn: mission.readyToTurnIn,
          shownInOverlay: filter.overlayShown && filter.isShown(mission.id),
        })),
      }
    },
  },
]
