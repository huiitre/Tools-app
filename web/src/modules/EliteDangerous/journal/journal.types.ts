// Un événement du journal, tel qu'écrit par le jeu : ses autres champs dépendent de son type.
export interface JournalEvent {
  timestamp: string
  event: string
  [field: string]: unknown
}

export interface JournalBatch {
  // Lot de tout l'historique, relu au démarrage de la lecture : ce qui précède est périmé.
  sessionStart: boolean
  // false : relecture au démarrage de Tools ; true : le jeu vient de l'écrire.
  live: boolean
  events: JournalEvent[]
}

// Fichier d'état réécrit en entier par le jeu à côté du journal (Status.json, NavRoute.json…).
export interface GameStateFile {
  name: string
  content: JournalEvent
}

export type JournalHandler = (event: JournalEvent, live: boolean) => void

export interface JournalSubscriber {
  // Nouvelle session ou changement de dossier : repartir d'un état vide.
  onReset: () => void
  // Un traitement par type d'événement (« FSDJump », « Location »…).
  handlers: Record<string, JournalHandler>
  // Un traitement par fichier d'état (« Status.json »…), rappelé à chaque réécriture.
  stateFiles?: Record<string, JournalHandler>
  // Fin de la relecture de l'historique : l'état est celui du moment, sans rejouer d'action par événement.
  onHistoryLoaded?: () => void
}

export type JournalState = 'stopped' | 'folder-missing' | 'waiting' | 'reading'

export interface JournalStatus {
  state: JournalState
  folder: string | null
  // Dossier choisi par l'utilisateur ; null = détection automatique.
  customFolder: string | null
  file: string | null
}

export interface JournalFolderResult {
  success: boolean
  error?: string
}
