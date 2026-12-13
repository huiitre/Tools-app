import type { JournalBatch, JournalEvent, JournalSubscriber } from './journal.types'

// Distribue les événements du journal aux adaptateurs de chaque domaine Elite (ex. navigation.journal.ts), qui les
// traduisent en données métier pour leur store. Stores, pages et overlays ne connaissent pas le journal.

const subscribers: JournalSubscriber[] = []
// Session en cours, gardée pour les adaptateurs branchés après coup.
let sessionEvents: JournalEvent[] = []

function deliver(subscriber: JournalSubscriber, event: JournalEvent, live: boolean): void {
  const handler = subscriber.handlers[event.event]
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
}

export function dispatchJournalBatch(batch: JournalBatch): void {
  if (batch.sessionStart) resetJournal()
  for (const event of batch.events) {
    sessionEvents.push(event)
    for (const subscriber of subscribers) deliver(subscriber, event, batch.live)
  }
}

export function resetJournal(): void {
  sessionEvents = []
  for (const subscriber of subscribers) subscriber.onReset()
}
