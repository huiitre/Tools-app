import { subscribeJournal } from '../journal/journal.dispatcher'
import type { JournalEvent } from '../journal/journal.types'
import { useNavigationStore } from './navigation.store'
import type { DockedStation, JumpTarget, NearbyBody, SystemArrival } from './navigation.types'

// Traduit les événements du journal en données de navigation : seul fichier de ce domaine à connaître leur format.

interface SystemEvent extends JournalEvent {
  StarSystem: string
  SystemAddress: number
  StarPos: number[]
}

interface BodyEvent extends JournalEvent {
  Body: string
  BodyID: number
}

interface StationEvent extends JournalEvent {
  StationName: string
  StationName_Localised?: string
  StationType: string
  MarketID: number
}

interface TargetEvent extends JournalEvent {
  Name: string
  SystemAddress: number
  StarClass: string
  RemainingJumpsInRoute?: number
}

function toArrival(event: SystemEvent, live: boolean): SystemArrival {
  return {
    system: {
      id64: event.SystemAddress,
      name: event.StarSystem,
      x: event.StarPos[0],
      y: event.StarPos[1],
      z: event.StarPos[2],
    },
    arrivedAt: event.timestamp,
    live,
  }
}

function toBody(event: BodyEvent): NearbyBody {
  return { bodyId: event.BodyID, name: event.Body }
}

function toStation(event: StationEvent): DockedStation {
  return {
    marketId: event.MarketID,
    name: event.StationName_Localised ?? event.StationName,
    type: event.StationType,
  }
}

function toTarget(event: TargetEvent): JumpTarget {
  return {
    id64: event.SystemAddress,
    name: event.Name,
    starClass: event.StarClass,
    remainingJumps: event.RemainingJumpsInRoute ?? null,
  }
}

export function connectNavigationToJournal(): void {
  const navigation = useNavigationStore()

  // Connexion au jeu ou saut du carrier : la position complète est donnée d'un coup.
  const onRelocated = (event: JournalEvent, live: boolean) => {
    // La cible choisie avant, depuis un autre endroit, ne vaut plus.
    navigation.clearJumpTarget()
    navigation.arriveInSystem(toArrival(event as SystemEvent, live))
    if (event.BodyType === 'Planet') navigation.approachBody(toBody(event as BodyEvent))
    if (event.Docked === true) navigation.dock(toStation(event as StationEvent))
  }

  subscribeJournal({
    onReset: () => navigation.reset(),
    handlers: {
      Location: onRelocated,
      CarrierJump: onRelocated,
      FSDJump: (event, live) => navigation.arriveInSystem(toArrival(event as SystemEvent, live)),
      ApproachBody: (event) => navigation.approachBody(toBody(event as BodyEvent)),
      LeaveBody: () => navigation.leaveBody(),
      Docked: (event) => navigation.dock(toStation(event as StationEvent)),
      Undocked: () => navigation.undock(),
      FSDTarget: (event) => navigation.selectJumpTarget(toTarget(event as TargetEvent)),
      NavRouteClear: () => navigation.clearJumpTarget(),
    },
  })
}
