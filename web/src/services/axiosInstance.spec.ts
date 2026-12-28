import { AxiosError, type AxiosResponse, type InternalAxiosRequestConfig } from 'axios'
import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it, vi } from 'vitest'

vi.hoisted(() => {
  vi.stubGlobal('localStorage', { getItem: () => null, setItem: () => undefined, removeItem: () => undefined })
  vi.stubGlobal('window', new EventTarget())
})

import { clientCore } from './axiosInstance'
import { errorMessage } from './errorMessage'

// Refus de l'API tel qu'il arrive du réseau.
const refuse = (status: number, data: unknown) => async (config: InternalAxiosRequestConfig): Promise<AxiosResponse> => {
  const response = { status, statusText: '', headers: {}, config, data } as AxiosResponse
  throw new AxiosError(`Request failed with status code ${status}`, 'ERR_BAD_REQUEST', config, null, response)
}

const shown = async (adapter: any, url = '/x') => {
  try {
    await clientCore.get(url, { adapter })
  } catch (error) {
    return errorMessage(error, 'Texte de l’écran')
  }
}

const problem = { code: 'NAME_TAKEN', message: 'Ce nom est déjà pris.' }

describe('message affiché après un appel refusé', () => {
  beforeEach(() => { setActivePinia(createPinia()) })

  it.each([400, 403, 404, 409, 500, 503])("rend celui de l'API (%i)", async status => {
    expect(await shown(refuse(status, problem))).toBe(problem.message)
  })

  it("rend celui de l'API pour un fichier demandé en blob", async () => {
    expect(await shown(refuse(404, new Blob([JSON.stringify(problem)])))).toBe(problem.message)
  })

  it("rend celui de l'API pour une connexion refusée", async () => {
    expect(await shown(refuse(401, problem), '/auth/login')).toBe(problem.message)
  })

  it("rend le texte de l'écran sans réponse exploitable", async () => {
    expect(await shown(refuse(502, '<html>Bad Gateway</html>'))).toBe('Texte de l’écran')
    expect(await shown(refuse(502, new Blob(['<html></html>'])))).toBe('Texte de l’écran')
    expect(await shown(async (config: any) => { throw new AxiosError('Network Error', 'ERR_NETWORK', config) })).toBe('Texte de l’écran')
  })
})
