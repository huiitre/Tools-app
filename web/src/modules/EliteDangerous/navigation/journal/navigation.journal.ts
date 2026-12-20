import { subscribeJournal } from '@/modules/EliteDangerous/journal/journal.dispatcher'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import type { DockedStation, JumpTarget, NearbyBody, SystemArrival } from '@/modules/EliteDangerous/navigation/types/navigation.types'
import type { PlottedRoute } from '@/modules/EliteDangerous/navigation/types/plottedRoute.types'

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
  StationServices?: string[]
}

interface TargetEvent extends JournalEvent {
  Name: string
  SystemAddress: number
  StarClass: string
  RemainingJumpsInRoute?: number
}

// Contenu de NavRoute.json ; « Route » vide quand la route est effacée.
interface RouteFile extends JournalEvent {
  Route?: Array<{ StarSystem: string; SystemAddress: number; StarClass: string; StarPos: number[] }>
}

interface StartJumpEvent extends JournalEvent {
  JumpType: string
  // Présents pour un saut vers un autre système.
  StarSystem?: string
  SystemAddress?: number
  StarClass?: string
}

// Status.json : seuls les champs utiles à la navigation.
interface StatusFile extends JournalEvent {
  Flags?: number
  GuiFocus?: number
}

const FLAG_FSD_CHARGING = 1 << 17
const FLAG_FSD_JUMP = 1 << 30
const GUI_FOCUS_GALAXY_MAP = 6

function toRoute(file: RouteFile): PlottedRoute {
  return { steps: (file.Route ?? []).map(step => ({ id64: step.SystemAddress, name: step.StarSystem, starClass: step.StarClass, x: step.StarPos[0], y: step.StarPos[1], z: step.StarPos[2] })) }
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
    services: event.StationServices ?? [],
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
      // Hyperespace seulement : la charge vers le supercruise écrit aussi StartJump.
      StartJump: (event) => {
        const jump = event as StartJumpEvent
        if (jump.JumpType !== 'Hyperspace' || jump.SystemAddress === undefined) return
        navigation.startJump(event.timestamp, { id64: jump.SystemAddress, name: jump.StarSystem ?? '', starClass: jump.StarClass ?? '', remainingJumps: null })
      },
      FSDTarget: (event) => navigation.selectJumpTarget(toTarget(event as TargetEvent)),
      NavRouteClear: () => navigation.clearJumpTarget(),
    },
    stateFiles: {
      'NavRoute.json': (file) => navigation.plotRoute(toRoute(file as RouteFile)),
      'Status.json': (file) => {
        const status = file as StatusFile
        navigation.setGalaxyMapOpen(status.GuiFocus === GUI_FOCUS_GALAXY_MAP)
        // FSD ni en charge ni en saut, après le début du saut : saut annulé.
        const flags = status.Flags ?? 0
        const active = (flags & (FLAG_FSD_CHARGING | FLAG_FSD_JUMP)) !== 0
        if (!active && navigation.jumpStartedAt !== null && status.timestamp > navigation.jumpStartedAt) navigation.cancelJump()
      },
    },
  })
}
