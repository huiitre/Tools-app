// Erreur dont le message, en français, peut être montré tel quel à l'utilisateur.
export class DisplayableError extends Error {
  constructor(message: string) {
    super(message)
    this.name = 'DisplayableError'
  }
}
