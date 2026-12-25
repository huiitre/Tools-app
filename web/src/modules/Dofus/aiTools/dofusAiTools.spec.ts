import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it, vi } from 'vitest'

vi.hoisted(() => vi.stubGlobal('localStorage', { getItem: () => null, setItem: () => undefined, removeItem: () => undefined }))
vi.mock('@/modules/Dofus/game/fetch/game.fetch')
vi.mock('@/modules/Dofus/catalogue/fetch/catalogue.fetch')
vi.mock('@/modules/Dofus/item/fetch/item.fetch')
vi.mock('@/modules/Dofus/workshop/fetch/workshop.fetch')
vi.mock('@/modules/Dofus/workshop/fetch/workshopItem.fetch')

import { useFetchSearch } from '@/modules/Dofus/catalogue/fetch/catalogue.fetch'
import { useDofusStore } from '@/modules/Dofus/dofus.store'
import { useFetchGameServers, useFetchGameVersions } from '@/modules/Dofus/game/fetch/game.fetch'
import { useFetchItemPrices } from '@/modules/Dofus/item/fetch/item.fetch'
import { useCreateWorkshop, useFetchWorkshopDetail, useFetchWorkshops } from '@/modules/Dofus/workshop/fetch/workshop.fetch'
import { useAddItemsToWorkshop, useUpdateIngredientQuantityObtained, useUpdateWorkshopItemQuantity } from '@/modules/Dofus/workshop/fetch/workshopItem.fetch'
import { DOFUS_AI_TOOLS } from './dofusAiTools'

const call = (name: string, args: object = {}): Promise<any> => DOFUS_AI_TOOLS.tools.find(tool => tool.name === name)!.run(args)
const item = (id: number, name: string, hasRecipe = true) => ({ id, name, level: 10, type: { name: 'Coiffe' }, hasRecipe })

describe('outils IA Dofus', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
    vi.clearAllMocks()
    vi.mocked(useFetchGameVersions).mockResolvedValue({ data: [{ id: 3, code: 'dofus3', name: 'Dofus 3' }] } as never)
    vi.mocked(useFetchGameServers).mockResolvedValue({ data: [{ id: 8, code: 's', name: 'Draconiros' }] } as never)
    vi.mocked(useFetchWorkshops).mockResolvedValue({ data: [] } as never)
    vi.mocked(useFetchItemPrices).mockResolvedValue({ data: [] } as never)
  })

  it('demande de choisir un jeu, puis charge seul le serveur et le rappelle', async () => {
    await expect(call('dofus_search_items', { search: 'cape' })).rejects.toThrow('Aucun jeu choisi')
    useDofusStore().currentGameVersionId = 3
    vi.mocked(useFetchSearch).mockResolvedValue({ data: { items: [item(1, 'Cape')], total: 1, page: 1, nextPage: null } } as never)
    expect(await call('dofus_search_items', { search: 'cape' })).toMatchObject({ game: 'Dofus 3', server: 'Draconiros', total: 1 })
  })

  it('refuse la banque hors de Dofus Retro au lieu de la dire vide', async () => {
    useDofusStore().currentGameVersionId = 3
    await expect(call('dofus_bank')).rejects.toThrow(/que pour Dofus Retro.*Dofus 3/)
    await expect(DOFUS_AI_TOOLS.pages.find(page => page.name === 'dofus_bank')!.check!()).rejects.toThrow('Dofus Retro')
  })

  it("ne crée l'atelier que si tous les objets sont reconnus", async () => {
    useDofusStore().currentGameVersionId = 3
    const known = [item(1, 'Gelano'), item(2, 'Gelano'), item(3, 'Coiffe du Bouftou'), item(4, 'Laine', false)]
    vi.mocked(useFetchSearch).mockImplementation(async ({ q }) => ({ data: { items: known.filter(entry => entry.name.includes(q ?? '') || String(entry.id) === q), nextPage: null } }) as never)
    vi.mocked(useCreateWorkshop).mockResolvedValue({ data: { id: 50, name: 'Essai', items: [] } } as never)
    vi.mocked(useAddItemsToWorkshop).mockResolvedValue([{ id: 500, item: known[1] }, { id: 501, item: known[2] }] as never)

    await expect(call('dofus_create_workshop', { name: 'Essai', items: [{ name: 'Coiffe du Bouftou' }, { name: 'Gelano' }] })).rejects.toThrow('id 2')
    await expect(call('dofus_create_workshop', { name: 'Essai', items: [{ name: 'Laine' }] })).rejects.toThrow('introuvable')
    expect(useCreateWorkshop).not.toHaveBeenCalled()

    await call('dofus_create_workshop', { name: 'Essai', items: [{ name: '2', quantity: 3 }, { name: 'Coiffe du Bouftou' }] })
    expect(useAddItemsToWorkshop).toHaveBeenCalledWith(50, [2, 3])
    expect(vi.mocked(useUpdateWorkshopItemQuantity).mock.calls).toEqual([[50, 500, 3]])
  })
  it("note les ressources avec l'identifiant de la liste, absent du détail", async () => {
    useDofusStore().currentGameVersionId = 3
    const items = [{ id: 1, item: item(1, 'Cape'), ingredients: [{ id: 9, item: item(4, 'Laine', false), quantityRequired: 10, quantityObtained: 4 }] }]
    vi.mocked(useFetchWorkshops).mockResolvedValue({ data: [{ id: 50, name: 'Essai', items }] } as never)
    vi.mocked(useFetchWorkshopDetail).mockResolvedValue({ data: { name: 'Essai', items } } as never)

    expect(await call('dofus_set_obtained', { workshop: 'essai', mode: 'add', resources: [{ name: 'laine', quantity: 3 }] }))
      .toMatchObject({ resources: [{ name: 'Laine', before: 4, now: 7, required: 10, missing: 3 }] })
    expect(vi.mocked(useUpdateIngredientQuantityObtained).mock.calls).toEqual([[50, 9, 7]])
  })
  it('signale les ateliers trouvés dans les archives', async () => {
    useDofusStore().currentGameVersionId = 3
    const workshop = (id: number, name: string, active: boolean) => ({ id, name, active, pinned: false, tags: [], breeds: [], jobs: [], items: [] })
    vi.mocked(useFetchWorkshops).mockResolvedValue({ data: [workshop(1, 'Cra eau', true), workshop(2, 'Cra feu', false), workshop(3, 'Runes', false)] } as never)

    expect(await call('dofus_workshops', { search: 'cra' })).toMatchObject({ alsoArchived: 1, workshops: [{ name: 'Cra eau' }] })
    expect(await call('dofus_workshops', { search: 'cra', archived: true })).toMatchObject({ alsoActive: 1, workshops: [{ name: 'Cra feu' }] })
  })
})
