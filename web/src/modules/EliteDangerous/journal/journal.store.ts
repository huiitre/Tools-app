import { defineStore } from 'pinia'
import { ref } from 'vue'
import { dispatchGameStateFile, dispatchJournalBatch, resetJournal } from './journal.dispatcher'
import type { JournalFolderResult, JournalStatus } from './journal.types'

// Pilotage de la lecture du journal (démarrage, dossier, état). Les données du jeu vivent dans les stores métier.
export const useEliteJournalStore = defineStore('eliteJournal', () => {
  const status = ref<JournalStatus>({ state: 'stopped', folder: null, customFolder: null, file: null })
  // Processus du jeu lancé (vérifié par Electron toutes les 5 s).
  const gameRunning = ref(false)
  let listening = false

  function listen() {
    if (listening || !window.electron) return
    listening = true
    window.electron.onEliteJournalBatch(dispatchJournalBatch)
    window.electron.onEliteGameStateFile(dispatchGameStateFile)
    window.electron.onEliteJournalStatus((next) => { status.value = next })
    window.electron.onEliteGameRunning((running) => { gameRunning.value = running })
  }

  async function start() {
    listen()
    await window.electron?.startEliteJournal()
  }

  async function stop() {
    await window.electron?.stopEliteJournal()
    resetJournal()
  }

  // null = revenir à la détection automatique.
  async function setFolder(folder: string | null): Promise<JournalFolderResult> {
    if (!window.electron) return { success: false, error: "Disponible seulement dans l'application." }
    const result = await window.electron.setEliteJournalFolder(folder)
    // L'ancien dossier ne compte plus, même si le nouveau ne contient encore aucun journal.
    if (result.success && status.value.state !== 'reading') resetJournal()
    return result
  }

  async function browseFolder(): Promise<string | null> {
    return await window.electron?.browseEliteJournalFolder() ?? null
  }

  return { status, gameRunning, start, stop, setFolder, browseFolder }
})
