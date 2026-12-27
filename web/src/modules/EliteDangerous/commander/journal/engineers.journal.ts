import { subscribeJournal } from '@/modules/EliteDangerous/journal/journal.dispatcher'
import type { EngineerProgressEntry, EngineerProgressEvent } from '@/modules/EliteDangerous/journal/journal.events'
import type { EngineerStanding } from '../types/commander.types'
import { useCommanderStore } from '../store/commander.store'
import { useCommanderSyncStore } from '../store/commanderSync.store'
import { useEngineersStore } from '../store/engineers.store'

const toStanding = (entry: EngineerProgressEntry): EngineerStanding => ({
  engineerId: entry.EngineerID,
  name: entry.Engineer,
  progress: entry.Progress,
  rank: entry.Rank ?? null,
  rankProgress: entry.RankProgress ?? null,
})

// Traduit le journal en progression chez les ingénieurs : liste complète au chargement, puis un ingénieur à la fois.
export function connectEngineersToJournal(): void {
  const commanderStore = useCommanderStore()
  const engineers = useEngineersStore()
  const sync = useCommanderSyncStore()

  subscribeJournal({
    // Gardés par commandant : l'état enregistré par l'API reste valable sans le journal.
    onReset: () => undefined,
    handlers: {
      EngineerProgress: (event) => {
        const progress = event as EngineerProgressEvent
        const fid = commanderStore.commander?.fid
        if (!fid) return
        if (progress.Engineers) {
          engineers.setEngineers({ commanderFid: fid, engineers: progress.Engineers.map(toStanding), at: event.timestamp })
        } else if (progress.EngineerID !== undefined && progress.Engineer && progress.Progress) {
          engineers.updateEngineer(fid, toStanding(progress as EngineerProgressEntry), event.timestamp)
        } else {
          return
        }
        const current = engineers.of(fid)
        if (current) sync.observe({ engineers: { engineers: current.engineers, at: current.at } })
      },
    },
  })
}
