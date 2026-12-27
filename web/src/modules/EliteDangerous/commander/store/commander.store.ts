import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import type { CommanderState, GameMode, RankKind } from '@/modules/EliteDangerous/commander/types/commander.types'
import { RANK_KINDS } from '@/modules/EliteDangerous/commander/utils/ranks'

// Commandant en jeu. Ne connaît ni la source de ces données, ni les pages qui les lisent.
export const useCommanderStore = defineStore('eliteCommander', () => {
  const commander = ref<CommanderState | null>(null)
  // Dernier commandant enregistré par l'API, pour les pages ouvertes sans le jeu.
  const lastKnownFid = ref<string | null>(null)
  // Commandant dont les pages montrent les données : celui en jeu, sinon le dernier connu.
  const shownFid = computed(() => commander.value?.fid ?? lastKnownFid.value)

  // Nouveau commandant (ou le même relancé) : ce qui venait de la session précédente ne vaut plus.
  function setCommander(fid: string, name: string, at: string) {
    commander.value = { fid, name, credits: null, gameMode: null, group: null, ranks: [], sessionStartedAt: at }
  }

  function startGame(fid: string, name: string, gameMode: GameMode | null, group: string | null, credits: number, at: string) {
    if (commander.value?.fid !== fid) setCommander(fid, name, at)
    commander.value = { ...commander.value!, name, gameMode, group, credits, sessionStartedAt: at }
  }

  // Solde de Status.json, ignoré s'il date d'avant le chargement de la partie (autre commandant).
  function updateBalance(credits: number, at: string) {
    if (!commander.value || at < commander.value.sessionStartedAt) return
    commander.value = { ...commander.value, credits }
  }

  function setRanks(ranks: Partial<Record<RankKind, number>>) {
    if (!commander.value) return
    const previous = commander.value.ranks
    commander.value = {
      ...commander.value,
      ranks: RANK_KINDS.filter(kind => ranks[kind] !== undefined).map(kind => ({
        kind,
        rank: ranks[kind]!,
        progress: previous.find(item => item.kind === kind)?.progress ?? null,
      })),
    }
  }

  function setProgress(progress: Partial<Record<RankKind, number>>) {
    if (!commander.value) return
    commander.value = {
      ...commander.value,
      ranks: commander.value.ranks.map(item => ({ ...item, progress: progress[item.kind] ?? item.progress })),
    }
  }

  // Une promotion repart de 0 % vers le rang suivant.
  function promote(promotions: Partial<Record<RankKind, number>>) {
    if (!commander.value) return
    commander.value = {
      ...commander.value,
      ranks: commander.value.ranks.map(item => promotions[item.kind] === undefined ? item : { ...item, rank: promotions[item.kind]!, progress: 0 }),
    }
  }

  function setLastKnown(fid: string | null) {
    lastKnownFid.value = fid
  }

  function reset() {
    commander.value = null
  }

  return { commander, shownFid, setLastKnown, setCommander, startGame, updateBalance, setRanks, setProgress, promote, reset }
})
