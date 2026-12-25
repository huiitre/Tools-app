import type { GameStateFile, JournalBatch, JournalEvent, JournalHandler, JournalSubscriber } from './journal.types'

// Distribue les événements du journal aux adaptateurs de chaque domaine Elite (ex. navigation.journal.ts), qui les
// traduisent en données métier pour leur store. Stores, pages et overlays ne connaissent pas le journal.

const subscribers: JournalSubscriber[] = []
// Session en cours, gardée pour les adaptateurs branchés après coup.
let sessionEvents: JournalEvent[] = []
// Dernière version de chaque fichier d'état, gardée pour les adaptateurs branchés après coup.
let stateFiles = new Map<string, JournalEvent>()

function deliver(subscriber: JournalSubscriber, event: JournalEvent, live: boolean): void {
  call(subscriber.handlers[event.event], event, live)
}

function deliverStateFile(subscriber: JournalSubscriber, name: string, content: JournalEvent, live: boolean): void {
  call(subscriber.stateFiles?.[name], content, live)
}

function call(handler: JournalHandler | undefined, event: JournalEvent, live: boolean): void {
  if (!handler) return
  try {
    handler(event, live)
  } catch (e) {
    // Un abonné en erreur ne prive pas les autres de l'événement.
    console.error(`[EliteJournal] Traitement de ${event.event} impossible`, e)
  }
}

export function subscribeJournal(subscriber: JournalSubscriber): void {
  subscribers.push(subscriber)
  for (const event of sessionEvents) deliver(subscriber, event, false)
  for (const [name, content] of stateFiles) deliverStateFile(subscriber, name, content, false)
  if (sessionEvents.length > 0) historyLoaded(subscriber)
}

function historyLoaded(subscriber: JournalSubscriber): void {
  try {
    subscriber.onHistoryLoaded?.()
  } catch (e) {
    console.error('[EliteJournal] Fin de relecture impossible à traiter', e)
  }
}

export function dispatchGameStateFile(file: GameStateFile): void {
  stateFiles.set(file.name, file.content)
  for (const subscriber of subscribers) deliverStateFile(subscriber, file.name, file.content, true)
}

export function dispatchJournalBatch(batch: JournalBatch): void {
  if (batch.sessionStart) startSession()
  for (const event of batch.events) {
    sessionEvents.push(event)
    for (const subscriber of subscribers) deliver(subscriber, event, batch.live)
  }
  if (!batch.sessionStart) return
  for (const subscriber of subscribers) {
    // Lus avant l'historique mais plus récents que lui : ils ont le dernier mot (solde du commandant).
    for (const [name, content] of stateFiles) deliverStateFile(subscriber, name, content, false)
    historyLoaded(subscriber)
  }
}

// Historique relu (démarrage de la lecture, autre dossier) : il remplace tout ; les fichiers d'état restent ceux du jeu.
function startSession(): void {
  sessionEvents = []
  for (const subscriber of subscribers) subscriber.onReset()
}

export function resetJournal(): void {
  sessionEvents = []
  stateFiles = new Map()
  for (const subscriber of subscribers) subscriber.onReset()
}
