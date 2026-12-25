import type { CarrierRouteStep } from '../types/fleetCarrier.types'

// Trajet entre deux systèmes demandés.
export interface PlannedStage {
  systemName: string
  jumps: number
  distanceLy: number
}

export function plannedStages(steps: CarrierRouteStep[]): PlannedStage[] {
  const stages: PlannedStage[] = []
  let jumps = 0
  let distanceLy = 0
  steps.slice(1).forEach((step, index) => {
    jumps++
    distanceLy += step.distanceLy
    const last = index === steps.length - 2
    if (!step.isStop && !last) return
    stages.push({ systemName: step.systemName, jumps, distanceLy })
    jumps = 0
    distanceLy = 0
  })
  return stages
}
