import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { nextTick } from 'vue'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'

const storage = new Map<string, string>()
vi.stubGlobal('localStorage', {
  getItem: (key: string) => storage.get(key) ?? null,
  setItem: (key: string, value: string) => { storage.set(key, value) },
})
vi.mock('@/modules/Auth/auth.store', () => ({ useAuthStore: () => ({ hasModuleAccess: () => false }) }))

// Lignes du journal réel, réduites aux champs utiles.
const at = (time: string) => `2026-12-27T${time}Z`
const commander = (fid: string): JournalEvent => ({ timestamp: at('19:00:00'), event: 'Commander', FID: fid, Name: fid })
const pirate: JournalEvent = {
  timestamp: at('21:35:12'), event: 'MissionAccepted', MissionID: 1074934588, Name: 'Mission_Assassinate', LocalisedName: 'Assassinez Pirate connu : Sam Shadow',
  Faction: 'Red Squadron', TargetFaction: 'YZ Canis Minoris Blue Drug Empire', DestinationSystem: 'YZ Canis Minoris', DestinationStation: 'Ray Freeport', Expiry: '2026-12-28T21:30:24Z', Reward: 187081,
}
const donation: JournalEvent = { timestamp: at('21:01:43'), event: 'MissionAccepted', MissionID: 1074931365, Name: 'Mission_AltruismCredits', LocalisedName: 'Donnez 300&nbsp;000&nbsp;CR à la cause', Faction: 'Earth Defense Fleet', Expiry: '2026-12-28T00:48:13Z' }
const drones: JournalEvent = { timestamp: at('15:07:36'), event: 'MissionAccepted', MissionID: 1057912054, Name: 'Mission_Massacre_Skimmer_Refinery', Faction: 'ACE Exploration', TargetFaction: 'Rikba Atius Dynamic Commodities', KillCount: 2 }
const civilians: JournalEvent = {
  timestamp: '2026-12-29T17:56:16Z', event: 'MissionAccepted', MissionID: 1075101625, Name: 'Mission_Massacre_Illegal_BLOPS', LocalisedName: 'Contrat pour les forces spéciales',
  Faction: 'Alioth Independents', TargetFaction: 'Order of Kuk', KillCount: 12,
}
const thorium: JournalEvent = {
  timestamp: '2026-12-29T19:06:48Z', event: 'MissionAccepted', MissionID: 1075107421, Name: 'Mission_Collect_Industrial', LocalisedName: 'Notre industrie a besoin de 755 unités de : Thorium',
  Faction: 'Alioth Independents', Commodity: '$Thorium_Name;', Commodity_Localised: 'Thorium', Count: 755, DestinationSystem: 'Stheno', DestinationStation: 'Heisenberg Platform', Wing: true, Reward: 15916214,
}
const deposit: JournalEvent = {
  timestamp: '2026-12-29T19:31:08Z', event: 'CargoDepot', MissionID: 1075107421, UpdateType: 'Deliver', CargoType: 'Thorium', Count: 755, ItemsCollected: 0, ItemsDelivered: 755, TotalItemsToDeliver: 755, Progress: 0,
}
const permit: JournalEvent = {
  timestamp: '2026-12-29T21:11:08Z', event: 'MissionAccepted', MissionID: 1075118357, Name: 'MISSION_genericPermit1', LocalisedName: "Opportunité d'obtention de permis",
  Faction: 'Alioth Independents', Wing: false, Influence: 'None', Reputation: 'None',
}
const scan = (pilot: string, faction?: string): JournalEvent => ({ timestamp: '2026-12-29T18:10:47Z', event: 'ShipTargeted', PilotName_Localised: pilot, Faction: faction })
const crime = (victim: string, type = 'murder'): JournalEvent => ({ timestamp: '2026-12-29T18:10:56Z', event: 'CommitCrime', CrimeType: type, Victim: victim })
const redirected: JournalEvent = { timestamp: at('21:44:31'), event: 'MissionRedirected', MissionID: 1074934588, Name: 'Mission_Assassinate', NewDestinationStation: 'Ashby City', NewDestinationSystem: "Luyten's Star" }
const completed: JournalEvent = { timestamp: at('21:51:57'), event: 'MissionCompleted', MissionID: 1074934588, Name: 'Mission_Assassinate_name' }
const connection = (...ids: number[]): JournalEvent => ({
  timestamp: at('22:00:00'), event: 'Missions', Active: ids.map(MissionID => ({ MissionID, Name: 'Mission_TheDead_name', PassengerMission: false, Expires: 3600 })), Failed: [], Complete: [],
})

// Recharge les modules : même effet qu'un lancement de Tools.
async function launch(...history: JournalEvent[]) {
  vi.resetModules()
  setActivePinia(createPinia())
  const dispatcher = await import('@/modules/EliteDangerous/journal/journal.dispatcher')
  const { connectGameTextsToJournal } = await import('@/modules/EliteDangerous/gameTexts/journal/gameTexts.journal')
  connectGameTextsToJournal()
  const { connectCommanderToJournal } = await import('@/modules/EliteDangerous/commander/journal/commander.journal')
  connectCommanderToJournal()
  const { connectMissionsToJournal } = await import('./missions.journal')
  connectMissionsToJournal()
  const { useMissionsStore } = await import('../store/missions.store')
  const { useMissionFilterStore } = await import('../store/missionFilter.store')
  dispatcher.dispatchJournalBatch({ sessionStart: true, live: false, events: history })
  const play = (...events: JournalEvent[]) => dispatcher.dispatchJournalBatch({ sessionStart: false, live: true, events })
  return { missions: useMissionsStore(), filter: useMissionFilterStore(), play }
}

const ids = (missions: { id: number }[]) => missions.map(mission => mission.id)
const saved = () => JSON.parse(storage.get('elite.hiddenMissions')!)

beforeEach(() => storage.clear())

describe('missions depuis le journal', () => {
  it('lit une mission, puis où se la faire payer', async () => {
    const { missions, play } = await launch(commander('F1'), pirate)
    expect(missions.missions[0]).toMatchObject({
      title: 'Assassinez Pirate connu : Sam Shadow', destination: { system: 'YZ Canis Minoris', station: 'Ray Freeport' }, reward: 187081, targets: null, readyToTurnIn: false,
    })
    play(redirected)
    expect(missions.missions[0]).toMatchObject({ destination: { system: "Luyten's Star", station: 'Ashby City' }, readyToTurnIn: true })
    play(completed)
    expect(missions.missions).toEqual([])
  })

  it('nettoie le titre, sait quand les cibles ne se comptent pas, et garde une mission acceptée ailleurs', async () => {
    const { missions, play } = await launch(commander('F1'), donation, drones)
    expect(missions.missions[0]).toMatchObject({ title: 'Donnez 300\u00a0000\u00a0CR à la cause', destination: null })
    expect(missions.missions[1].targets).toEqual({ faction: 'Rikba Atius Dynamic Commodities', needed: 2, destroyed: null })
    play(connection(1074829689))
    expect(missions.missions).toMatchObject([{ id: 1074829689, title: 'TheDead', faction: null, expiresAt: '2026-12-27T23:00:00.000Z' }])
  })

  it('compte les cibles non recherchées par le meurtre et la faction scannée', async () => {
    const { missions, play } = await launch(commander('F1'), civilians)
    const destroyed = () => missions.missions[0].targets!.destroyed
    // Début de scan sans faction, puis complet ; l'agression qui précède le meurtre ne compte pas.
    play(scan('Gabriel'), scan('Gabriel', 'Order of Kuk'), crime('Gabriel', 'assault'), crime('Gabriel'))
    expect(destroyed()).toBe(1)
    play(scan('MinhLaBa', 'Terran Colonial Forces'), crime('MinhLaBa'), crime('Jamais scanné'))
    expect(destroyed()).toBe(1)
  })

  it('suit la marchandise de la soute au dépôt', async () => {
    const { missions, play } = await launch(commander('F1'), thorium)
    const { useShipStore } = await import('@/modules/EliteDangerous/ship/store/ship.store')
    expect(missions.progress[1075107421].label).toBe('755 Thorium')
    useShipStore().setCargo({ items: [{ symbol: 'thorium', count: 755 }], at: '2026-12-29T19:22:39Z' })
    expect(missions.progress[1075107421].label).toBe('À déposer')
    play(deposit)
    expect(missions.progress[1075107421].label).toBe('À rendre')
  })

  it("ne suit pas un permis, obtenu dès l'acceptation", async () => {
    const { missions } = await launch(commander('F1'), permit, donation)
    expect(ids(missions.missions)).toEqual([1074931365])
  })

  it("ne montre que les missions du commandant en jeu", async () => {
    const { missions } = await launch(commander('F1'), pirate, commander('F2'), donation)
    expect(ids(missions.missions)).toEqual([1074931365])
  })
})

describe("missions montrées dans l'overlay", () => {
  it('retient les missions décochées au lancement suivant ; une nouvelle est cochée', async () => {
    const before = await launch(commander('F1'), pirate, donation)
    before.filter.toggle(1074934588)
    await nextTick()

    const after = await launch(commander('F1'), pirate, donation, drones)
    expect(ids(after.filter.overlayMissions)).toEqual([1074931365, 1057912054])
    after.filter.toggle(1074934588)
    expect(after.filter.overlayMissions).toHaveLength(3)
  })

  it('oublie une mission terminée, en direct comme pendant que Tools était fermé', async () => {
    const live = await launch(commander('F1'), pirate, donation)
    live.filter.toggle(1074934588)
    live.filter.toggle(1074931365)
    live.play(completed)
    await nextTick()
    expect(saved()).toEqual({ F1: [1074931365] })

    // Aucun événement de fin : seule la liste de connexion le dit.
    await launch(commander('F1'), pirate, completed, donation, connection())
    await nextTick()
    expect(saved()).toEqual({})
  })

  it("garde les choix d'un commandant absent des journaux lus", async () => {
    storage.set('elite.hiddenMissions', JSON.stringify({ F9: [5] }))
    const { filter } = await launch(commander('F1'), pirate)
    filter.toggle(1074934588)
    await nextTick()
    expect(saved()).toEqual({ F9: [5], F1: [1074934588] })
  })
})
