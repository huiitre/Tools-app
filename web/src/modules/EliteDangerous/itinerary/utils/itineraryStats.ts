import type { ItineraryBody, ItineraryRouteData, ItinerarySystem, ItineraryType } from '../types/itinerary.types'
import { formatCr, formatLightYears } from './itineraryFormat'

export type StatTone = 'primary' | 'blue' | 'orange' | 'green'

export interface ItineraryStat {
  label: string
  value: string | number
  tone?: StatTone
}

function sum(values: number[]): number {
  return values.reduce((total, value) => total + value, 0)
}

// Les espèces présentes ne sont connues que des exports exobiologie de Spansh.
export function hasSpecies(systems: ItinerarySystem[]): boolean {
  return systems.some(system => system.bodies.some(body => (body.landmarks?.length ?? 0) > 0))
}

export function bodySpeciesValue(body: ItineraryBody): number {
  return sum((body.landmarks ?? []).map(landmark => landmark.value))
}

function bodyValue(body: ItineraryBody, withSpecies: boolean): number {
  return withSpecies ? bodySpeciesValue(body) : body.estimated_mapping_value || 0
}

export function systemValue(system: ItinerarySystem, withSpecies: boolean): number {
  return sum(system.bodies.map(body => bodyValue(body, withSpecies)))
}

function remainingBodiesValue(systems: ItinerarySystem[], stepIndex: number, bodiesDone: number[], withSpecies: boolean): number {
  const doneHere = (systems[stepIndex]?.bodies ?? []).filter(body => bodiesDone.includes(body.id64))
  const ahead = sum(systems.slice(stepIndex).map(system => systemValue(system, withSpecies)))
  return ahead - sum(doneHere.map(body => bodyValue(body, withSpecies)))
}

function distance(systems: ItinerarySystem[]): number {
  return sum(systems.map(system => system.distance ?? 0))
}

function jumps(systems: ItinerarySystem[]): number {
  return sum(systems.map(system => system.jumps || 0))
}

function tradeProfit(systems: ItinerarySystem[]): number {
  return sum(systems.map(system => system.trade?.profit ?? 0))
}

function workCount(systems: ItinerarySystem[]): number {
  return sum(systems.map(system => system.engineer?.works.length ?? 0))
}

// L'étape en cours est déjà rejointe : il reste les distances et les ventes des suivantes.
function stepsAhead(systems: ItinerarySystem[], stepIndex: number): ItinerarySystem[] {
  return systems.slice(stepIndex + 1)
}

function planetStats(systems: ItinerarySystem[], stepIndex: number, bodiesDone: number[]): ItineraryStat[][] {
  const bodies = systems.flatMap(system => system.bodies)
  const withSpecies = hasSpecies(systems)
  const total = sum(systems.map(system => systemValue(system, withSpecies)))
  const remaining = remainingBodiesValue(systems, stepIndex, bodiesDone, withSpecies)

  if (withSpecies) {
    const landmarks = bodies.flatMap(body => body.landmarks ?? [])
    const genera = [...new Set(landmarks.map(landmark => landmark.type))]
    return [
      [
        { label: 'Sites bio', value: sum(landmarks.map(landmark => landmark.count)), tone: 'green' },
        ...genera.map((genus): ItineraryStat => ({
          label: genus,
          value: sum(landmarks.filter(landmark => landmark.type === genus).map(landmark => landmark.count)),
          tone: 'green',
        })),
      ],
      [
        { label: 'Val. bio totale', value: formatCr(total), tone: 'green' },
        { label: 'Val. restante', value: formatCr(remaining), tone: 'primary' },
      ],
    ]
  }

  return [
    [
      { label: 'Water Worlds', value: bodies.filter(body => body.subtype?.toLowerCase().includes('water')).length, tone: 'blue' },
      { label: 'HMC', value: bodies.filter(body => body.subtype?.toLowerCase().includes('high metal')).length, tone: 'orange' },
      { label: 'Terraformables', value: bodies.filter(body => body.is_terraformable).length, tone: 'green' },
    ],
    [
      { label: 'Val. scan totale', value: formatCr(sum(bodies.map(body => body.estimated_scan_value || 0))) },
      { label: 'Val. map totale', value: formatCr(total), tone: 'green' },
      { label: 'Val. restante', value: formatCr(remaining), tone: 'primary' },
    ],
  ]
}

function distanceStats(systems: ItinerarySystem[], stepIndex: number): ItineraryStat[] {
  return [
    { label: 'Distance totale', value: formatLightYears(distance(systems)) },
    { label: 'Distance restante', value: formatLightYears(distance(stepsAhead(systems, stepIndex))), tone: 'primary' },
  ]
}

function travelStats(systems: ItinerarySystem[], stepIndex: number): ItineraryStat[][] {
  const neutrons = systems.filter(system => system.travel?.neutron).length
  const refuels = systems.filter(system => system.travel?.refuel).length

  // Absents plutôt qu'à zéro : le plotter neutron, par exemple, ne dit rien du carburant.
  const stops: ItineraryStat[] = []
  if (neutrons) stops.push({ label: 'Étoiles à neutrons', value: neutrons, tone: 'blue' })
  if (refuels) stops.push({ label: 'Pleins à faire', value: refuels, tone: 'orange' })
  return [distanceStats(systems, stepIndex), stops]
}

// Une boucle commerciale ne donne pas de quantité : son profit est celui d'une tonne.
function profitLabel(systems: ItinerarySystem[]): string {
  const perTon = systems.some(system => system.trade?.sell.some(goods => !goods.amount))
  return perTon ? 'Profit par tonne' : 'Profit total'
}

function tradeStats(systems: ItinerarySystem[], stepIndex: number): ItineraryStat[][] {
  return [
    distanceStats(systems, stepIndex),
    [
      { label: profitLabel(systems), value: formatCr(tradeProfit(systems)), tone: 'green' },
      { label: 'Profit restant', value: formatCr(tradeProfit(stepsAhead(systems, stepIndex))), tone: 'primary' },
    ],
  ]
}

function engineerStats(systems: ItinerarySystem[], stepIndex: number): ItineraryStat[][] {
  return [
    distanceStats(systems, stepIndex),
    [
      { label: 'Améliorations', value: workCount(systems), tone: 'green' },
      { label: 'Restantes', value: workCount(systems.slice(stepIndex)), tone: 'primary' },
    ],
  ]
}

function typeStats(type: ItineraryType, systems: ItinerarySystem[], stepIndex: number, bodiesDone: number[]): ItineraryStat[][] {
  switch (type) {
    case 'travel': return travelStats(systems, stepIndex)
    case 'trade': return tradeStats(systems, stepIndex)
    case 'engineers': return engineerStats(systems, stepIndex)
    default: return planetStats(systems, stepIndex, bodiesDone)
  }
}

function parameterStats(params: ItineraryRouteData['parameters']): ItineraryStat[] {
  const stats: ItineraryStat[] = []
  if (params.range) stats.push({ label: 'Portée', value: `${params.range} al` })
  if (params.min_value) stats.push({ label: 'Val. min', value: formatCr(Number(params.min_value)) })
  if (params.radius) stats.push({ label: 'Rayon', value: `${params.radius} al` })
  return stats
}

// Statistiques en tête de page : communes, propres au type, puis paramètres de la route.
export function statGroups(
  type: ItineraryType,
  systems: ItinerarySystem[],
  stepIndex: number,
  bodiesDone: number[],
  params: ItineraryRouteData['parameters'],
): ItineraryStat[][] {
  const common: ItineraryStat[] = [{ label: 'Systèmes', value: systems.length, tone: 'primary' }]
  const bodyCount = sum(systems.map(system => system.bodies.length))
  if (bodyCount) common.push({ label: 'Corps', value: bodyCount, tone: 'blue' })
  if (jumps(systems)) {
    // Une route de planètes n'a pas son départ dans ses étapes : le saut vers l'étape en cours reste à faire.
    const ahead = bodyCount ? systems.slice(stepIndex) : stepsAhead(systems, stepIndex)
    common.push({ label: 'Sauts totaux', value: jumps(systems) }, { label: 'Sauts restants', value: jumps(ahead), tone: 'primary' })
  }
  return [common, ...typeStats(type, systems, stepIndex, bodiesDone), parameterStats(params)].filter(group => group.length > 0)
}

// Résumé en pied de page.
export function footerStats(type: ItineraryType, systems: ItinerarySystem[], stepIndex: number, bodiesDone: number[]): ItineraryStat[] {
  switch (type) {
    case 'travel': return distanceStats(systems, stepIndex)
    case 'trade': return tradeStats(systems, stepIndex)[1]
    case 'engineers': return engineerStats(systems, stepIndex)[1]
    default: {
      const withSpecies = hasSpecies(systems)
      return [
        { label: 'Corps', value: sum(systems.map(system => system.bodies.length)) },
        { label: withSpecies ? 'Val. bio' : 'Val. map', value: formatCr(sum(systems.map(system => systemValue(system, withSpecies)))) },
        { label: 'Restante', value: formatCr(remainingBodiesValue(systems, stepIndex, bodiesDone, withSpecies)), tone: 'primary' },
      ]
    }
  }
}
