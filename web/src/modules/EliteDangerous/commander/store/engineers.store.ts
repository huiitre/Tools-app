import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import type { CommanderEngineers, EngineerStanding } from '../types/commander.types'
import { useCommanderStore } from './commander.store'

// Progression chez les ingénieurs : dernier état enregistré par l'API, puis le jeu en direct.
export const useEngineersStore = defineStore('eliteEngineers', () => {
  const commanderStore = useCommanderStore()
  const known = ref<CommanderEngineers[]>([])

  const engineers = computed<EngineerStanding[]>(() => of(commanderStore.shownFid)?.engineers ?? [])

  function of(commanderFid: string | null): CommanderEngineers | null {
    return known.value.find(entry => entry.commanderFid === commanderFid) ?? null
  }

  // Un relevé plus ancien que l'état connu est ignoré.
  function setEngineers(seen: CommanderEngineers) {
    const current = of(seen.commanderFid)
    if (current && current.at > seen.at) return
    known.value = [...known.value.filter(entry => entry.commanderFid !== seen.commanderFid), seen]
  }

  // Un changement de progression seul ne redonne pas le rang : garder celui connu.
  function updateEngineer(commanderFid: string, standing: EngineerStanding, at: string) {
    const engineers = of(commanderFid)?.engineers ?? []
    const previous = engineers.find(engineer => engineer.engineerId === standing.engineerId)
    const updated = {
      ...standing,
      rank: standing.rank ?? previous?.rank ?? null,
      rankProgress: standing.rankProgress ?? previous?.rankProgress ?? null,
    }
    setEngineers({
      commanderFid,
      engineers: previous ? engineers.map(engineer => engineer === previous ? updated : engineer) : [...engineers, updated],
      at,
    })
  }

  function clear() {
    known.value = []
  }

  return { engineers, of, setEngineers, updateEngineer, clear }
})
