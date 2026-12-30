// Débit d'EDDN, le flux des données que les joueurs partagent. history : un relevé toutes les 5 secondes, sur 10 minutes.
export interface EddnActivity {
  // Faux : l'écoute est coupée par la configuration du serveur (QA).
  available: boolean
  listening: boolean
  lastMessageAt: string | null
  messagesPerMinute: number
  history: number[]
}

// off : réception coupée sur ce poste ; stopped : écoute coupée par un administrateur ; silent : plus rien n'arrive.
export type EddnState = 'off' | 'stopped' | 'silent' | 'live'
