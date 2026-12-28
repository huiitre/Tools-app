import { DisplayableError } from './DisplayableError'

// Erreur renvoyée par l'API, avec son message.
export class ApiException extends DisplayableError {
  readonly status?: number
  readonly code?: string

  constructor(message: string, status?: number, code?: string) {
    super(message)
    this.name = 'ApiException'
    this.status = status
    this.code = code
  }
}
