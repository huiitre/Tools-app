import { AxiosError } from 'axios'
import { describe, expect, it } from 'vitest'
import { ApiException } from './ApiException'
import { DisplayableError } from './DisplayableError'
import { errorMessage } from './errorMessage'

describe('errorMessage', () => {
  it("rend le message de l'API ou de Tools", () => {
    expect(errorMessage(new ApiException('Ce nom est déjà pris.', 409, 'NAME_TAKEN'), 'Échec')).toBe('Ce nom est déjà pris.')
    expect(errorMessage(new DisplayableError('Position inconnue.'), 'Échec')).toBe('Position inconnue.')
  })

  it("rend le texte de l'écran pour toute erreur technique", () => {
    expect(errorMessage(new AxiosError('Network Error', 'ERR_NETWORK'), 'Échec')).toBe('Échec')
    expect(errorMessage(new TypeError('x is undefined'), 'Échec')).toBe('Échec')
    expect(errorMessage(new ApiException(''), 'Échec')).toBe('Échec')
    expect(errorMessage(undefined, 'Échec')).toBe('Échec')
  })
})
