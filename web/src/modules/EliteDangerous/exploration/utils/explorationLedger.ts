import type { BodyMapping, BodyScan, ExplorationLedger, ScannedBody, ScannedSystem, UnsoldExploration } from '@/modules/EliteDangerous/exploration/types/exploration.types'
import { FULL_MAP_BONUS_PER_BODY, FULL_SCAN_BONUS_PER_BODY, bodyValue } from './cartographicValue'

// Suivi des données de découverte non vendues sur tout l'historique (règle d'Elite Nexus) : un scan ou une
// cartographie nouvelle s'ajoute, une vente chez Universal Cartographics retire les systèmes vendus, une mort perd tout.

export function newLedger(): ExplorationLedger {
  return { systems: new Map(), currentAddress: null, odyssey: false }
}

export function enterSystem(ledger: ExplorationLedger, address: number): void {
  ledger.currentAddress = address !== 0 ? address : null
}

// Les anciennes versions du jeu omettaient parfois l'adresse : la ligne vaut pour le système courant.
function filedUnder(ledger: ExplorationLedger, address: number): number | null {
  return address !== 0 ? address : ledger.currentAddress
}

function systemOf(ledger: ExplorationLedger, address: number, name: string): ScannedSystem {
  let system = ledger.systems.get(address)
  if (!system) {
    system = { address, name, bodies: new Map(), fssBodyCount: null, allBodiesFound: false, sold: false, soldOnce: false, lost: false, skippedInSale: false }
    ledger.systems.set(address, system)
  }
  if (system.name === '' && name !== '') system.name = name
  return system
}

function bodyOf(system: ScannedSystem, bodyId: number): ScannedBody {
  let body = system.bodies.get(bodyId)
  if (!body) {
    body = {
      bodyId, kind: 'other', starType: null, stellarMass: null, planetClass: null, terraformable: false, massEm: null,
      wasDiscovered: null, wasMapped: null, hasScan: false, scanType: '', mapped: false, probesUsed: null,
      efficiencyTarget: null, unsold: false, mapSold: false,
    }
    system.bodies.set(bodyId, body)
  }
  return body
}

export function recordScan(ledger: ExplorationLedger, scan: BodyScan): void {
  const address = filedUnder(ledger, scan.systemAddress)
  if (address === null) return
  const system = systemOf(ledger, address, scan.systemName)
  const held = !system.sold
  const body = bodyOf(system, scan.bodyId)
  const first = !body.hasScan
  const wasScanned = body.hasScan && body.scanType !== 'NavBeaconDetail'
  body.kind = scan.starType ? 'star' : scan.planetClass ? 'planet' : 'other'
  body.starType = scan.starType
  body.stellarMass = scan.stellarMass
  body.planetClass = scan.planetClass
  body.terraformable = scan.terraformState === 'Terraformable' || scan.terraformState === 'Terraforming'
  body.massEm = scan.massEm
  if (body.wasDiscovered === null) body.wasDiscovered = scan.wasDiscovered
  if (body.wasMapped === null) body.wasMapped = scan.wasMapped
  body.scanType = scan.scanType
  body.hasScan = true
  // Un astre scanné pour la première fois est une donnée nouvelle, même dans un système déjà vendu ; un balisage
  // de navigation ne compte qu'avec des données non vendues.
  const newData = !wasScanned && scan.scanType !== 'NavBeaconDetail'
  if (newData || (first && held)) body.unsold = true
  if (newData) {
    system.sold = false
    system.skippedInSale = false
  }
}

export function recordFssDiscovery(ledger: ExplorationLedger, systemAddress: number, systemName: string, bodyCount: number): void {
  const address = filedUnder(ledger, systemAddress)
  if (address !== null) systemOf(ledger, address, systemName).fssBodyCount = bodyCount
}

export function recordAllBodiesFound(ledger: ExplorationLedger, systemAddress: number, systemName: string, count: number): void {
  const address = filedUnder(ledger, systemAddress)
  if (address === null) return
  const system = systemOf(ledger, address, systemName)
  system.allBodiesFound = true
  if (system.fssBodyCount === null) system.fssBodyCount = count
}

export function recordMapping(ledger: ExplorationLedger, mapping: BodyMapping): void {
  const address = filedUnder(ledger, mapping.systemAddress)
  if (address === null) return
  const system = systemOf(ledger, address, '')
  const body = bodyOf(system, mapping.bodyId)
  body.mapped = true
  body.probesUsed = mapping.probesUsed
  body.efficiencyTarget = mapping.efficiencyTarget
  // Cartographier est une donnée nouvelle, sauf une cartographie déjà vendue ou un anneau (sans valeur).
  const ring = mapping.bodyName.endsWith(' Ring') || (body.hasScan && body.kind === 'other')
  if (!body.mapSold && !ring) {
    body.unsold = true
    system.sold = false
  }
}

// Vente : les systèmes listés sont vendus ; ceux laissés de côté, le jeu ne les achète probablement pas.
export function recordSale(ledger: ExplorationLedger, systemNames: string[]): void {
  const sold = new Set(systemNames.map(name => name.toLowerCase()))
  for (const system of ledger.systems.values()) {
    if (sold.has(system.name.toLowerCase())) {
      for (const body of system.bodies.values()) {
        body.mapSold = body.mapSold || (body.mapped && body.unsold)
        body.unsold = false
      }
      system.sold = true
      system.soldOnce = true
      system.lost = false
      system.skippedInSale = false
    } else if (!system.sold && scannedBodies(system) > 0 && ledger.currentAddress !== system.address) {
      system.skippedInSale = true
    }
  }
}

// Mort : les données non vendues sont perdues, ce qui a été vendu le reste.
export function recordDeath(ledger: ExplorationLedger): void {
  for (const system of ledger.systems.values()) {
    if (system.sold) continue
    for (const body of system.bodies.values()) body.unsold = false
    system.sold = true
    system.lost = scannedBodies(system) > 0
  }
}

function scannedBodies(system: ScannedSystem): number {
  let count = 0
  for (const body of system.bodies.values()) if (body.hasScan && body.kind !== 'other') count++
  return count
}

// Tant que rien n'a été vendu ni perdu ici : tout, bonus compris ; ensuite, les astres scannés ou cartographiés depuis.
function systemUnsoldValue(system: ScannedSystem, odyssey: boolean): number {
  const bodies = [...system.bodies.values()]
  if (system.soldOnce || system.lost) return bodies.filter(body => body.unsold).reduce((total, body) => total + bodyValue(body, odyssey), 0)
  let total = bodies.reduce((sum, body) => sum + bodyValue(body, odyssey), 0)
  if (system.allBodiesFound) total += FULL_SCAN_BONUS_PER_BODY * (system.fssBodyCount ?? 0)
  const mappable = bodies.filter(body => body.kind === 'planet')
  if (mappable.length > 0 && system.allBodiesFound && mappable.every(body => body.mapped)) total += FULL_MAP_BONUS_PER_BODY * mappable.length
  return total
}

export function unsoldExploration(ledger: ExplorationLedger): UnsoldExploration {
  let systems = 0
  let total = 0
  for (const system of ledger.systems.values()) {
    if (system.sold || system.skippedInSale || scannedBodies(system) === 0) continue
    systems++
    total += systemUnsoldValue(system, ledger.odyssey)
  }
  return { systems, total }
}
