import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { useAuthStore } from '@/modules/Auth/auth.store'
import toast from '@/services/toast'
import { AiToolDispatcher } from './aiToolDispatcher'
import { findByName } from './aiToolNames'
import type { AiToolModule } from './aiTools.types'

vi.mock('@/services/toast', () => ({ default: { info: vi.fn(), error: vi.fn() } }))

const describeTool = (name: string, readOnly: boolean) => ({ name, title: name, description: '', readOnly, inputSchema: {} })

describe("distributeur d'outils IA", () => {
  const run = async (args: object) => ({ args })
  const failing = async () => { throw new Error('Refusé') }
  const module: AiToolModule = {
    code: 'elite_dangerous',
    tools: [{ ...describeTool('elite_read', true), run }, { ...describeTool('elite_write', false), run }, { ...describeTool('elite_fail', false), run: failing }],
    pages: [
      { name: 'elite_ships', description: 'vaisseaux.', route: 'ships', query: { view: 'ships' }, findItem: async name => ({ label: `Projet ${name}`, query: { build: '4' } }) },
      { name: 'elite_carrier', description: 'carrier.', route: 'carrier' },
    ],
  }
  const router = { push: vi.fn(async ({ name }) => { router.currentRoute.value.name = name }), currentRoute: { value: { name: '' } } }
  const dispatcher = new AiToolDispatcher([module], router as never)
  let dialog: object | null = null

  function signIn(modules: string[]) {
    const role = { code: 'READ_ONLY', active: true }
    useAuthStore().user = { id: '1', modules: modules.map(code => ({ code, active: true, role })) } as never
  }

  beforeEach(() => {
    setActivePinia(createPinia())
    vi.clearAllMocks()
    dialog = null
    vi.stubGlobal('document', { querySelector: () => dialog })
  })

  it("cache les outils d'un module fermé à l'utilisateur", async () => {
    signIn(['elite_dangerous'])
    expect(dispatcher.list().map(tool => tool.name)).toEqual(['elite_read', 'elite_write', 'elite_fail', 'tools_show_page'])
    signIn([])
    expect(dispatcher.list()).toEqual([])
    await expect(dispatcher.call('elite_read', {})).rejects.toThrow('Outil inconnu')
  })

  it('signale une modification réussie, et elle seule', async () => {
    signIn(['elite_dangerous'])
    expect(await dispatcher.call('elite_read', { a: 1 })).toEqual({ args: { a: 1 } })
    await expect(dispatcher.call('elite_fail', {})).rejects.toThrow('Refusé')
    expect(toast.info).not.toHaveBeenCalled()
    await dispatcher.call('elite_write', {})
    expect(toast.info).toHaveBeenCalledOnce()
  })

  it("affiche une page, au besoin sur un élément, mais jamais par-dessus une saisie en cours", async () => {
    signIn(['elite_dangerous'])
    expect(await dispatcher.call('tools_show_page', { page: 'elite_ships', item: 'T9' })).toEqual({ shown: 'elite_ships', item: 'Projet T9' })
    expect(router.push).toHaveBeenCalledWith({ name: 'ships', params: undefined, query: { view: 'ships', build: '4' } })
    await expect(dispatcher.call('tools_show_page', { page: 'elite_carrier', item: 'x' })).rejects.toThrow('retire item')

    dialog = { getAttribute: () => 'Équiper' }
    await expect(dispatcher.call('tools_show_page', { page: 'elite_carrier' })).rejects.toThrow('« Équiper » ouverte')
    expect(router.push).toHaveBeenCalledOnce()
  })
})

describe('findByName', () => {
  const find = (query: string) => findByName(['Stratum', 'Stratum Tectonicas', 'Géantes à vie'], query, 'Recherche', name => [name])

  it("préfère le nom exact, ignore les accents et cite les choix en cas de doute", () => {
    expect(find('stratum')).toBe('Stratum')
    expect(find('geantes vie')).toBe('Géantes à vie')
    expect(() => find('rien')).toThrow('Choix : Stratum ; Stratum Tectonicas ; Géantes à vie')
    expect(() => findByName(['Sol A', 'Sol B'], 'sol', 'Système', name => [name])).toThrow('plusieurs réponses')
  })
})
