import { subscribeJournal } from '@/modules/EliteDangerous/journal/journal.dispatcher'
import type { JournalEvent } from '@/modules/EliteDangerous/journal/journal.types'
import type { BoardingEvent, BodyEvent, FsdTargetEvent, NavRouteFile, StartJumpEvent, StationEvent, StatusFile, SystemArrivalEvent } from '@/modules/EliteDangerous/journal/journal.events'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import type { DockedStation, JumpTarget, NearbyBody, SystemArrival } from '@/modules/EliteDangerous/navigation/types/navigation.types'
import type { PlottedRoute } from '@/modules/EliteDangerous/navigation/types/plottedRoute.types'

// Traduit les événements du journal en données de navigation : seul fichier de ce domaine à connaître leur format.

// Contenu de NavRoute.json ; « Route » vide quand la route est effacée.
// Status.json : seuls les champs utiles à la navigation.
const FLAG_FSD_CHARGING = 1 << 17
const FLAG_FSD_JUMP = 1 << 30
const GUI_FOCUS_GALAXY_MAP = 6

function toRoute(file: NavRouteFile): PlottedRoute {
  return { steps: (file.Route ?? []).map(step => ({ id64: step.SystemAddress, name: step.StarSystem, starClass: step.StarClass, x: step.StarPos[0], y: step.StarPos[1], z: step.StarPos[2] })) }
}

function toArrival(event: SystemArrivalEvent, live: boolean): SystemArrival {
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

function toTarget(event: FsdTargetEvent): JumpTarget {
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
    navigation.arriveInSystem(toArrival(event as SystemArrivalEvent, live))
    if (event.BodyType === 'Planet') navigation.approachBody(toBody(event as BodyEvent))
    // À pied dans une station : amarré ou non, le commandant y est.
    if (event.Docked === true || (event.OnFoot === true && event.MarketID !== undefined)) navigation.dock(toStation(event as StationEvent))
  }

  subscribeJournal({
    onReset: () => navigation.reset(),
    handlers: {
      Location: onRelocated,
      CarrierJump: onRelocated,
      FSDJump: (event, live) => navigation.arriveInSystem(toArrival(event as SystemArrivalEvent, live)),
      ApproachBody: (event) => navigation.approachBody(toBody(event as BodyEvent)),
      LeaveBody: () => navigation.leaveBody(),
      Docked: (event) => navigation.dock(toStation(event as StationEvent)),
      Undocked: () => navigation.undock(),
      // Navette ou vaisseau d'un autre : le commandant s'en va, même si son vaisseau reste amarré.
      Embark: (event) => {
        const boarding = event as BoardingEvent
        if (boarding.Taxi || boarding.Multicrew) navigation.undock()
      },
      Disembark: (event) => {
        const landing = event as BoardingEvent
        if (landing.MarketID !== undefined && landing.MarketID !== navigation.dockedStation?.marketId) navigation.dock(toStation(event as StationEvent))
      },
      // Hyperespace seulement : la charge vers le supercruise écrit aussi StartJump.
      StartJump: (event) => {
        const jump = event as StartJumpEvent
        if (jump.JumpType !== 'Hyperspace' || jump.SystemAddress === undefined) return
        navigation.startJump(event.timestamp, { id64: jump.SystemAddress, name: jump.StarSystem ?? '', starClass: jump.StarClass ?? '', remainingJumps: null })
      },
      FSDTarget: (event) => navigation.selectJumpTarget(toTarget(event as FsdTargetEvent)),
      NavRouteClear: () => navigation.clearJumpTarget(),
    },
    stateFiles: {
      'NavRoute.json': (file) => navigation.plotRoute(toRoute(file as NavRouteFile)),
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
