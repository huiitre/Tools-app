import { useEliteJournalStore } from '@/modules/EliteDangerous/journal/journal.store'

// Sans journal lu, une liste vide voudrait dire « rien » alors que Tools ne sait pas.
export function requireJournal(): void {
  if (useEliteJournalStore().status.state !== 'reading') throw new Error("Le journal du jeu n'est pas lu : vérifie son dossier dans Tools, réglages d'Elite Dangerous.")
}
