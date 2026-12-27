import { subscribeJournal } from '@/modules/EliteDangerous/journal/journal.dispatcher'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import type { CommanderEvent, LoadGameEvent, StatusFile } from '@/modules/EliteDangerous/journal/journal.events'
import type { GameMode, RankKind } from '@/modules/EliteDangerous/commander/types/commander.types'
import { useCommanderStore } from '@/modules/EliteDangerous/commander/store/commander.store'
import { useCommanderSyncStore } from '@/modules/EliteDangerous/commander/store/commanderSync.store'
import { useInventoryStore } from '@/modules/EliteDangerous/commander/store/inventory.store'
import { RANK_KINDS } from '@/modules/EliteDangerous/commander/utils/ranks'

// Traduit le journal et Status.json en état du commandant : seul fichier de ce domaine à connaître leur format.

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
  const inventory = useInventoryStore()
  const sync = useCommanderSyncStore()

  // Autre commandant : l'inventaire du précédent n'est pas le sien.
  const forgetOtherInventory = (fid: string) => {
    if (commander.commander && commander.commander.fid !== fid) inventory.reset()
  }

  subscribeJournal({
    onReset: () => {
      commander.reset()
      sync.reset()
    },
    handlers: {
      Commander: (event) => {
        const game = event as CommanderEvent
        forgetOtherInventory(game.FID)
        commander.setCommander(game.FID, game.Name, game.timestamp)
      },
      LoadGame: (event) => {
        const game = event as LoadGameEvent
        forgetOtherInventory(game.FID)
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
