import { DisplayableError } from './DisplayableError'

// Message à montrer à l'utilisateur : celui de l'API (ou de Tools), sinon le texte de l'écran.
export function errorMessage(error: unknown, fallback: string): string {
  return error instanceof DisplayableError && error.message ? error.message : fallback
}
