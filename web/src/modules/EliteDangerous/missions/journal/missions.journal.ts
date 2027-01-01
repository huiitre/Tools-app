import { gameText } from '@/modules/EliteDangerous/gameTexts/gameText'
import { subscribeJournal } from '@/modules/EliteDangerous/journal/journal.dispatcher'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import { bareSymbolOf } from '@/modules/EliteDangerous/journal/stockLines'
import type {
  CargoDepotEvent, CommitCrimeEvent, KillRewardEvent, ListedMission, MissionAcceptedEvent, MissionEvent, MissionRedirectedEvent, MissionsEvent,
  ShipTargetedEvent,
} from '@/modules/EliteDangerous/journal/journal.events'
import { useMissionFilterStore } from '../store/missionFilter.store'
import { useMissionsStore } from '../store/missions.store'
import type { Mission, MissionCargo, MissionDestination, MissionTargets } from '../types/missions.types'

// Traduit les événements de mission, les primes et les meurtres en missions en cours : seul fichier de ce domaine à connaître leur format.

// Drones de surface : aucune prime n'est écrite quand on en détruit un.
const UNCOUNTED_KILLS = /skimmer/i

// Permis d'accès à un système : obtenu dès l'acceptation, le jeu n'écrit jamais la fin de la mission.
const DONE_ON_ACCEPT = /genericpermit/i

// Le jeu écrit ses espaces insécables en HTML (« 300&nbsp;000 CR »).
const cleanTitle = (title: string) => title.replaceAll('&nbsp;', '\u00a0')

// « Mission_TheDead_name » → « TheDead », faute de titre.
const titleFromName = (name: string) => name.replace(/^mission_/i, '').replace(/_name$/i, '').replaceAll('_', ' ')

function toDestination(system: string | undefined, station: string | undefined): MissionDestination | null {
  return system ? { system, station: station || null } : null
}

function toTargets(event: MissionAcceptedEvent): MissionTargets | null {
  if (!event.KillCount || !event.TargetFaction) return null
  return { faction: event.TargetFaction, needed: event.KillCount, destroyed: UNCOUNTED_KILLS.test(event.Name) ? null : 0 }
}

function toCargo(event: MissionAcceptedEvent): MissionCargo | null {
  if (!event.Commodity || !event.Count) return null
  const symbol = bareSymbolOf(event.Commodity)
  return { symbol, name: gameText(symbol) ?? symbol, needed: event.Count, delivered: 0, depot: event.Wing === true }
}

function toMission(event: MissionAcceptedEvent): Mission {
  return {
    id: event.MissionID,
    title: cleanTitle(event.LocalisedName ?? titleFromName(event.Name)),
    faction: event.Faction,
    destination: toDestination(event.DestinationSystem, event.DestinationStation ?? event.DestinationSettlement),
    expiresAt: event.Expiry ?? null,
    reward: event.Reward ?? null,
    targets: toTargets(event),
    cargo: toCargo(event),
    readyToTurnIn: false,
  }
}

// La liste de connexion ne donne que l'identifiant, le type et les secondes restantes (0 : sans date limite).
function toListedMission(listed: ListedMission, at: string): Mission {
  return {
    id: listed.MissionID,
    title: titleFromName(listed.Name),
    faction: null,
    destination: null,
    expiresAt: listed.Expires > 0 ? new Date(Date.parse(at) + listed.Expires * 1000).toISOString() : null,
    reward: null,
    targets: null,
    cargo: null,
    readyToTurnIn: false,
  }
}

export function connectMissionsToJournal(): void {
  const missions = useMissionsStore()
  const filter = useMissionFilterStore()
  // Faction des pilotes scannés, par nom : un meurtre ne cite que le nom de la victime.
  const scannedFactions = new Map<string, string>()

  // Pendant la relecture, une mission peut encore manquer : le tri attend la fin de l'historique.
  const forgetEnded = (live: boolean) => {
    if (live) filter.forgetEnded()
  }
  const onEnd = (event: JournalEvent, live: boolean) => {
    missions.end((event as MissionEvent).MissionID)
    forgetEnded(live)
  }
  const onKill = (event: JournalEvent) => {
    const victimFaction = (event as KillRewardEvent).VictimFaction
    if (victimFaction) missions.kill(victimFaction)
  }
  // Une cible non recherchée ne rapporte aucune prime : le jeu n'écrit que le crime.
  const onCrime = (event: JournalEvent) => {
    const { CrimeType, Victim } = event as CommitCrimeEvent
    const victimFaction = CrimeType === 'murder' && Victim ? scannedFactions.get(Victim) : undefined
    if (victimFaction) missions.kill(victimFaction)
  }

  subscribeJournal({
    onReset: () => {
      missions.reset()
      scannedFactions.clear()
    },
    onHistoryLoaded: () => filter.forgetEnded(),
    handlers: {
      MissionAccepted: (event) => {
        const accepted = event as MissionAcceptedEvent
        if (!DONE_ON_ACCEPT.test(accepted.Name)) missions.accept(toMission(accepted))
      },
      MissionRedirected: (event) => {
        const redirected = event as MissionRedirectedEvent
        missions.redirect(redirected.MissionID, toDestination(redirected.NewDestinationSystem, redirected.NewDestinationStation))
      },
      MissionCompleted: onEnd,
      MissionFailed: onEnd,
      MissionAbandoned: onEnd,
      Missions: (event, live) => {
        const { Active, Complete, timestamp } = event as MissionsEvent
        missions.check({
          active: [...Active, ...Complete].map(listed => toListedMission(listed, timestamp)),
          readyIds: Complete.map(listed => listed.MissionID),
        })
        forgetEnded(live)
      },
      Bounty: onKill,
      FactionKillBond: onKill,
      ShipTargeted: (event) => {
        const { PilotName_Localised, Faction } = event as ShipTargetedEvent
        if (PilotName_Localised && Faction) scannedFactions.set(PilotName_Localised, Faction)
      },
      CommitCrime: onCrime,
      CargoDepot: (event) => {
        const { MissionID, ItemsDelivered } = event as CargoDepotEvent
        missions.deposit(MissionID, ItemsDelivered)
      },
    },
  })
}
