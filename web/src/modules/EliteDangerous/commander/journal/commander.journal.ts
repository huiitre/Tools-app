import { subscribeJournal } from '@/modules/EliteDangerous/journal/journal.dispatcher'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import type { GameMode, RankKind } from '@/modules/EliteDangerous/commander/types/commander.types'
import { useCommanderStore } from '@/modules/EliteDangerous/commander/store/commander.store'
import { RANK_KINDS } from '@/modules/EliteDangerous/commander/utils/ranks'

// Traduit le journal et Status.json en état du commandant : seul fichier de ce domaine à connaître leur format.

interface CommanderEvent extends JournalEvent {
  FID: string
  Name: string
}

interface LoadGameEvent extends JournalEvent {
  FID: string
  Commander: string
  GameMode?: GameMode
  Group?: string
  Credits: number
}

interface StatusFile extends JournalEvent {
  Balance?: number
}

// Rank, Progress et Promotion : un champ numérique par échelle concernée.
function rankFields(event: JournalEvent): Partial<Record<RankKind, number>> {
  const fields: Partial<Record<RankKind, number>> = {}
  for (const kind of RANK_KINDS) {
    const value = event[kind]
    if (typeof value === 'number') fields[kind] = value
  }
  return fields
}

export function connectCommanderToJournal(): void {
  const commander = useCommanderStore()

  subscribeJournal({
    onReset: () => commander.reset(),
    handlers: {
      Commander: (event) => {
        const game = event as CommanderEvent
        commander.setCommander(game.FID, game.Name, game.timestamp)
      },
      LoadGame: (event) => {
        const game = event as LoadGameEvent
        commander.startGame(game.FID, game.Commander, game.GameMode ?? null, game.Group ?? null, game.Credits, game.timestamp)
      },
      Rank: (event) => commander.setRanks(rankFields(event)),
      Progress: (event) => commander.setProgress(rankFields(event)),
      Promotion: (event) => commander.promote(rankFields(event)),
    },
    stateFiles: {
      'Status.json': (file) => {
        const balance = (file as StatusFile).Balance
        if (typeof balance === 'number') commander.updateBalance(balance, file.timestamp)
      },
    },
  })
}
