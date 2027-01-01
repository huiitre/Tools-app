import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import * as commanderFetch from '@/modules/EliteDangerous/commander/fetch/commander.fetch'
import * as engineeringFetch from '@/modules/EliteDangerous/engineering/fetch/engineering.fetch'
import * as outfittingFetch from '@/modules/EliteDangerous/engineering/fetch/outfitting.fetch'
import * as itineraryFetch from '@/modules/EliteDangerous/itinerary/fetch/itinerary.fetch'
import { useItineraryStore } from '@/modules/EliteDangerous/itinerary/store/itinerary.store'
import * as searchFetch from '@/modules/EliteDangerous/search/fetch/search.fetch'
import { useBodySearchStore } from '@/modules/EliteDangerous/search/store/bodySearch.store'
import { useCommanderStore } from '@/modules/EliteDangerous/commander/store/commander.store'
import { useEliteJournalStore } from '@/modules/EliteDangerous/journal/journal.store'
import { useMissionFilterStore } from '@/modules/EliteDangerous/missions/store/missionFilter.store'
import { useMissionsStore } from '@/modules/EliteDangerous/missions/store/missions.store'
import { emptyCriteria } from '@/modules/EliteDangerous/search/utils/bodySearchCriteria'
import { fetchFootfall } from '@/modules/EliteDangerous/system/fetch/galaxy.fetch'
import { routes } from '@/modules/EliteDangerous/elitedangerous.routes'
import { ELITE_AI_TOOLS } from './eliteAiTools'

vi.mock('@/modules/EliteDangerous/commander/fetch/commander.fetch')
vi.mock('@/modules/EliteDangerous/engineering/fetch/engineering.fetch')
vi.mock('@/modules/EliteDangerous/engineering/fetch/outfitting.fetch')
vi.mock('@/modules/EliteDangerous/itinerary/fetch/itinerary.fetch')
vi.mock('@/modules/EliteDangerous/search/fetch/search.fetch')
vi.mock('@/modules/EliteDangerous/system/fetch/galaxy.fetch')
vi.mock('@/modules/EliteDangerous/itinerary/utils/itineraryClipboard')

const call = (name: string, args: object = {}): Promise<any> => ELITE_AI_TOOLS.tools.find(tool => tool.name === name)!.run(args)

const planet = (system: string, id64: number) => ({ id64, name: `${system} 1`, subtype: 'Rocky body', distance_to_arrival: 5, estimated_scan_value: 1, estimated_mapping_value: 1 })
const systems = ['Un', 'Deux', 'Trois', 'Quatre'].map((name, index) => ({ id64: index + 1, name, jumps: 1, bodies: [planet(name, 100 + index)] }))
const route = {
  id: 'r1', name: 'Tour Stratum', source: 'spansh', type: 'exobiology', totalSystems: 4, currentSystemIndex: 1, currentBodiesDone: [], createdAt: '', updatedAt: '2026-01-01T00:00:00Z',
  routeData: JSON.stringify({ result: systems, parameters: {} }),
}
const found = [1, 2].map(id => ({ id64: id, name: `Trouvé ${id}`, distance: id, bodies: [{ bodyId: 1, name: `Trouvé ${id} 1`, subtype: 'Rocky body', atmosphere: null, distanceToArrival: 5 }] }))

describe('outils IA Elite', () => {
  beforeEach(() => {
    vi.stubGlobal('localStorage', { getItem: () => null, setItem: () => undefined, removeItem: () => undefined })
    setActivePinia(createPinia())
    vi.clearAllMocks()
    vi.mocked(itineraryFetch.fetchItineraries).mockResolvedValue({ data: [{ ...route }] } as never)
    vi.mocked(itineraryFetch.fetchItinerary).mockResolvedValue({ data: { ...route } } as never)
    vi.mocked(searchFetch.fetchSearches).mockResolvedValue({ data: [{ id: 1, code: 'stratum', name: 'Stratum', type: 'body', criteria: { ...emptyCriteria(), minBiologicalSignals: 1 } }] } as never)
    vi.mocked(searchFetch.searchBodies).mockResolvedValue({ data: { total: 2, bodyCount: 2, systems: found } } as never)
    vi.mocked(searchFetch.createBodyItinerary).mockResolvedValue({ data: { id: 'r2', source: 'Sol' } } as never)
  })

  it("suit un itinéraire, rend l'étape en cours et les suivantes, sans ouvrir la page dessus", async () => {
    await expect(call('elite_current_route')).rejects.toThrow('Aucun itinéraire suivi')
    await call('elite_follow_route', { action: 'follow', route: 'stratum' })

    const answer = await call('elite_current_route', { count: 1 })
    expect(answer).toMatchObject({ name: 'Tour Stratum', followed: true, step: 2, stepCount: 4, current: { name: 'Deux' } })
    expect(answer.next.map((step: { system: string }) => step.system)).toEqual(['Trois'])
    expect(useItineraryStore().currentItinerary).toBeNull()

    await call('elite_follow_route', { action: 'pause' })
    expect(useItineraryStore().trackedItinerary).toBeNull()
  })

  it('cherche, vérifie le ×5 puis crée un itinéraire avec ce qui reste', async () => {
    await expect(call('elite_search_bodies')).rejects.toThrow('origin')
    useNavigationStore().arriveInSystem({ system: { id64: 9, name: 'Ici', x: 1, y: 2, z: 3 }, arrivedAt: 't', live: true })

    await call('elite_search_bodies', { search: 'stratum', atmospheres: ['Dioxyde de carbone fine'], gravity: { max: 0.5 } })
    expect(searchFetch.searchBodies).toHaveBeenCalledWith(expect.objectContaining({
      origin: 'Ici', minBiologicalSignals: 1, atmospheres: ['Thin Carbon dioxide'], gravity: { min: null, max: 0.5 },
    }), { x: 1, y: 2, z: 3 })

    vi.mocked(fetchFootfall).mockImplementation(async (id64, bodyIds) => bodyIds.map(bodyId => ({ bodyId, wasFootfalled: id64 === 1, seenAt: null })))
    expect(await call('elite_check_first_footfall')).toMatchObject({ finished: true, neverFootfalled: 1, alreadyFootfalledAndRemoved: 1, systemsKept: 1 })

    await call('elite_create_route', { name: 'Essai', jumpRange: 60 })
    expect(searchFetch.createBodyItinerary).toHaveBeenCalledWith(expect.objectContaining({ name: 'Essai', range: 60, systems: [found[1]] }))
    expect(useBodySearchStore().result?.systems).toHaveLength(2)
  })

  it('cherche des systèmes en français puis enregistre la recherche pour tous', async () => {
    await expect(call('elite_save_search', { name: 'Essai', kind: 'systems' })).rejects.toThrow('Aucune recherche')
    useNavigationStore().arriveInSystem({ system: { id64: 9, name: 'Ici', x: 1, y: 2, z: 3 }, arrivedAt: 't', live: true })
    vi.mocked(searchFetch.fetchSearches).mockResolvedValue({ data: [] } as never)
    vi.mocked(searchFetch.searchSystems).mockResolvedValue({ data: { total: 1, systems: [{ id64: 4, name: 'Mulachi', distance: 51.13, factionState: 'War', population: 5 }] } } as never)
    vi.mocked(searchFetch.saveSystemSearch).mockResolvedValue({ data: { id: 3 } } as never)

    const answer = await call('elite_search_systems', { allegiances: ['Indépendant'], factionStates: ['Guerre'], population: { min: 1 } })
    expect(searchFetch.searchSystems).toHaveBeenCalledWith(expect.objectContaining({ allegiances: ['Independent'], factionStates: ['War'] }), { x: 1, y: 2, z: 3 })
    expect(answer).toMatchObject({ from: 'Ici', totalSystems: 1, systems: [{ system: 'Mulachi', distanceLy: 51.1, factionState: 'Guerre' }] })

    await call('elite_save_search', { name: 'Essai', kind: 'systems', shared: true })
    expect(searchFetch.saveSystemSearch).toHaveBeenCalledWith('SYSTEMS', 'Essai', expect.objectContaining({ factionStates: ['War'] }))
  })

  it("liste les missions, à rendre d'abord, et dit lesquelles l'overlay montre", async () => {
    await expect(call('elite_missions')).rejects.toThrow('journal')
    useEliteJournalStore().status.state = 'reading'
    useCommanderStore().setCommander('F1', 'Test', 't')
    const mission = { title: 'A', faction: 'F', destination: null, expiresAt: null, reward: null, targets: null, cargo: null, readyToTurnIn: false }
    useMissionsStore().accept({ ...mission, id: 1 })
    useMissionsStore().accept({ ...mission, id: 2, title: 'B', readyToTurnIn: true })
    useMissionFilterStore().toggle(1)
    useMissionFilterStore().overlayShown = true
    expect(await call('elite_missions')).toMatchObject({ missions: [{ title: 'B', shownInOverlay: true }, { title: 'A', shownInOverlay: false }] })
  })

  describe('ingénierie et vaisseaux', () => {
    const FSD = 'Frame Shift Drive'
    const grades = [1, 2, 3].map(grade => ({ grade, ingredients: [], engineers: [], effects: [] }))
    const recipes = [
      { target: FSD, name: 'Increased FSD Range', experimental: false, journalCodes: [], grades },
      { target: FSD, name: 'Mass Manager', experimental: true, journalCodes: [], grades: [] },
    ]
    const drive = { slot: 'FrameShiftDrive', item: 'fsd', name: FSD, nameFr: null, target: FSD, engineering: { level: 2, quality: 1 }, blueprint: 'Increased FSD Range' }
    const fleet = { commanderFid: 'F1', commanderName: 'Test', engineers: null, ships: [{ shipId: 7, type: 'mandalay', name: 'Flèche', ident: 'HU-1', at: '', modules: [drive] }] }
    const range = { blueprint: 'Increased FSD Range', grade: 2, experimental: 'Mass Manager', modifiers: [] }
    const build = { id: 4, commanderFid: 'F1', name: 'Explo', ship: 'mandalay', sourceShipId: null, modules: [{ slot: 'FrameShiftDrive', module: 'a5', engineering: range }, { slot: 'Radar', module: 'r1', engineering: null }] }
    const fitted = { key: 'a5', class: 5, rating: 'A', name: FSD, nameFr: null, mount: null, preEngineered: false, target: FSD }

    beforeEach(() => {
      vi.mocked(commanderFetch.fetchCommanderProfiles).mockResolvedValue({ data: [fleet] } as never)
      vi.mocked(engineeringFetch.fetchShipBlueprints).mockResolvedValue({ data: recipes } as never)
      vi.mocked(engineeringFetch.fetchWishlist).mockResolvedValue({ data: [] } as never)
      vi.mocked(engineeringFetch.addWishlistLine).mockImplementation(async line => ({ data: { ...line, id: 12, buildId: null } }) as never)
      vi.mocked(outfittingFetch.fetchShipBuilds).mockResolvedValue({ data: [build] } as never)
      vi.mocked(outfittingFetch.fetchSlotModules).mockResolvedValue({ data: [fitted, { ...fitted, key: 'b5', rating: 'B' }] } as never)
      vi.mocked(outfittingFetch.updateShipBuild).mockImplementation(async (id, name, modules) => ({ data: { ...build, id, name, modules } }) as never)
      vi.mocked(outfittingFetch.evaluateBuild).mockResolvedValue({ data: { ship: 'mandalay', slots: [], statistics: {}, problems: [] } } as never)
    })

    it('ajoute seulement les grades qui restent à faire, et refuse un doublon', async () => {
      const order = { action: 'add', ship: 'flèche', module: 'frame shift drive', blueprint: 'range' }
      expect(await call('elite_update_wishlist', order)).toMatchObject({ rollsByGrade: [0, 0, 3, 0, 0], line: { lineId: 12, ship: 'Mandalay HU-1' } })
      await expect(call('elite_update_wishlist', { ...order, grade: 2 })).rejects.toThrow('déjà posé')

      const known = { id: 12, commanderFid: 'F1', shipId: 7, slot: 'FrameShiftDrive', target: FSD, buildId: null }
      vi.mocked(engineeringFetch.fetchWishlist).mockResolvedValue({ data: [known] } as never)
      await expect(call('elite_update_wishlist', order)).rejects.toThrow('ligne 12')
      expect(engineeringFetch.addWishlistLine).toHaveBeenCalledOnce()
    })

    it('règle les essais d\'une ligne, puis les remet en automatique', async () => {
      const line = { id: 12, commanderFid: 'F1', shipId: 7, slot: 'FrameShiftDrive', target: FSD, buildId: null, blueprint: 'Increased FSD Range', experimental: 'Mass Manager', rolls: [1, 2, 3, 0, 0], manualRolls: false }
      vi.mocked(engineeringFetch.fetchWishlist).mockResolvedValue({ data: [line] } as never)
      vi.mocked(engineeringFetch.updateWishlistLine).mockImplementation(async (_, change) => {
        vi.mocked(engineeringFetch.fetchWishlist).mockResolvedValue({ data: [{ ...line, ...change }] } as never)
        return { data: { ...line, ...change } } as never
      })

      expect(await call('elite_update_wishlist', { action: 'setRolls', lineId: 12, rollsByGrade: [5, 5, 5, 0, 0] })).toMatchObject({ rollsByGrade: [5, 5, 5, 0, 0], rolls: 'à la main' })
      expect(engineeringFetch.updateWishlistLine).toHaveBeenCalledWith(12, { blueprint: 'Increased FSD Range', experimental: 'Mass Manager', rolls: [5, 5, 5, 0, 0], manualRolls: true })
      expect(await call('elite_update_wishlist', { action: 'setRolls', lineId: 12 })).toMatchObject({ rolls: 'automatiques' })
      await expect(call('elite_update_wishlist', { action: 'setRolls', lineId: 99 })).rejects.toThrow('Aucune ligne 99')
    })

    it('dit ce que chaque ingénieur améliore, et le détail de celui demandé', async () => {
      const hera = { name: 'Hera Tani', system: 'Kuwemaki', base: 'The Jet\'s Hole', odyssey: false, distance: 292.6, progress: null, rank: null, step: 'DONE', referrers: [], unlockItems: [] }
      const plant = { target: 'Power Plant', name: 'Armoured', experimental: false, journalCodes: [], grades: [{ grade: 5, ingredients: [], engineers: ['Hera Tani'], effects: [] }] }
      vi.mocked(engineeringFetch.fetchShipBlueprints).mockResolvedValue({ data: [plant] } as never)
      vi.mocked(engineeringFetch.fetchCrafts).mockResolvedValue({ data: [] } as never)
      vi.mocked(engineeringFetch.fetchEngineerPlans).mockResolvedValue({ data: [{ commanderFid: 'F1', visits: [], unlocks: [], engineers: [hera] }] } as never)

      expect(await call('elite_engineer_works')).toEqual([{ engineer: 'Hera Tani', onFoot: false, improves: ['Générateur G5'] }])
      expect(await call('elite_engineer_works', { engineer: 'hera' })).toMatchObject({ system: 'Kuwemaki', improves: [{ plans: [{ name: 'Armoured', topGrade: 5 }] }] })
      await expect(call('elite_engineer_works', { engineer: 'zzz' })).rejects.toThrow('Hera Tani')
    })

    it('retrouve un projet ou un vaisseau à montrer, sur des pages qui existent', async () => {
      const page = (name: string) => ELITE_AI_TOOLS.pages.find(candidate => candidate.name === name)!
      expect((await page('elite_ships').findItem!('explo')).query).toEqual({ build: '4' })
      expect((await page('elite_ships').findItem!('mandalay')).query).toEqual({ ship: '7' })
      expect((await page('elite_itineraries').findItem!('stratum')).query).toEqual({ open: 'r1' })
      const known = JSON.stringify(routes)
      for (const { route: name } of ELITE_AI_TOOLS.pages) expect(known).toContain(`"name":"${name}"`)
    })

    it('dit où acheter les nouveaux modules d\'un projet, et ce que chaque station vend', async () => {
      const sheet = (...modules: object[]) => ({ data: { ship: 'mandalay', slots: modules.map(module => ({ slot: 'S', category: 'internal', size: 5, module })), statistics: {}, problems: [] } }) as never
      const scoop = { ...fitted, key: 'scoop', item: 'scoop', rating: 'B', name: 'Fuel Scoop' }
      vi.mocked(outfittingFetch.evaluateBuild).mockResolvedValue(sheet({ ...fitted, item: 'a5' }, scoop))
      vi.mocked(outfittingFetch.fetchStockShip).mockResolvedValue(sheet({ ...fitted, item: 'a5' }))
      vi.mocked(outfittingFetch.fetchModuleSellers).mockResolvedValue({
        data: { stations: [{ station: 'Wang City', system: 'Duamta', systemId: 9, needsPermit: true, distance: 9.9, distanceToArrival: 300, pad: 'L', readAt: null, modules: ['scoop', 'mandalay'] }], ambiguous: [] },
      } as never)

      await expect(call('elite_module_sellers', { project: 'explo' })).rejects.toThrow('Position')
      useNavigationStore().arriveInSystem({ system: { id64: 1, name: 'Sol', x: 0, y: 0, z: 0 } } as never)
      expect(await call('elite_module_sellers', { project: 'explo' })).toMatchObject({
        from: 'Sol', toBuy: ['Mandalay', '5B Fuel Scoop'], stations: [{ station: 'Wang City', permitRequired: true, sells: ['Mandalay', '5B Fuel Scoop'], lacks: [] }], noStationFound: [],
      })
      expect(outfittingFetch.fetchModuleSellers).toHaveBeenCalledWith([{ symbol: 'mandalay', label: 'Mandalay', ship: true }, { symbol: 'scoop', label: '5B Fuel Scoop', ship: false }], expect.objectContaining({ name: 'Sol' }), false)
    })

    it("change un emplacement d'un projet et garde tout le reste", async () => {
      await call('elite_save_ship_build', { name: 'explo', changes: [{ slot: 'FrameShiftDrive', grade: 3 }] })
      const engineering = { ...range, grade: 3, modifiers: null }
      expect(outfittingFetch.updateShipBuild).toHaveBeenCalledWith(4, 'Explo', [build.modules[1], { slot: 'FrameShiftDrive', module: 'a5', engineering }])

      await expect(call('elite_save_ship_build', { name: 'explo', changes: [{ slot: 'FrameShiftDrive', grade: 5 }] })).rejects.toThrow('pas de grade 5')
      await expect(call('elite_save_ship_build', { name: 'explo', basedOn: 'mandalay' })).rejects.toThrow('existe déjà')
      await expect(call('elite_save_ship_build', { name: 'nouveau' })).rejects.toThrow('basedOn')
    })
  })

  it('dit que le journal manque au lieu de rendre une liste vide', async () => {
    await expect(call('elite_unsold_samples')).rejects.toThrow('journal')
  })
})
