import type { AiTool } from '@/modules/Core/AiTools/aiTools.types'
import { fetchFleetCarriers } from '@/modules/EliteDangerous/fleetCarrier/fetch/fleetCarrier.fetch'

export const FLEET_CARRIER_AI_TOOLS: AiTool[] = [
  {
    name: 'elite_fleet_carrier',
    title: 'Fleet carrier',
    description: "Fleet carrier du commandant : position, solde, entretien par semaine, date à laquelle l'argent manquera, tritium, distance maximale possible, place à bord. Pour son itinéraire : elite_carrier_route.",
    readOnly: true,
    inputSchema: { type: 'object', properties: {}, additionalProperties: false },
    run: async () => ({
      carriers: (await fetchFleetCarriers()).data.map(({ name, callsign, position, finance, balance, fuel, range, services, status, jump }) => ({
        name,
        callsign,
        system: position?.systemName,
        lastBalanceRead: finance,
        // Prélèvements du jeudi seulement, sans les recettes ni le coût des sauts.
        forecast: balance,
        tritium: fuel,
        // Distance maximale : réservoir seul, puis avec le tritium de la soute.
        maxRange: range,
        weeklyCosts: services.filter(service => service.weeklyCost > 0).map(({ label, suspended, weeklyCost }) => ({ label, suspended, weeklyCost })),
        hold: status && { totalCapacity: status.totalCapacity, cargo: status.cargo, tritium: status.holdTritium, freeSpace: status.freeSpace },
        lastJump: jump && { system: jump.systemName, departsAt: jump.departsAt, cancelled: jump.cancelled },
      })),
    }),
  },
  {
    name: 'elite_carrier_route',
    title: 'Itinéraire du carrier',
    description: "Prochaines étapes de l'itinéraire du fleet carrier, avec le tritium nécessaire et les pleins à faire.",
    readOnly: true,
    inputSchema: {
      type: 'object',
      properties: { count: { type: 'integer', minimum: 1, maximum: 100, description: "Nombre d'étapes à venir, 10 par défaut." } },
      additionalProperties: false,
    },
    run: async (args: { count?: number }) => {
      const carriers = (await fetchFleetCarriers()).data.flatMap(({ name, position, route }) => route ? [{ name, position, route }] : [])
      if (carriers.length === 0) throw new Error("Aucun itinéraire de carrier en cours. Il s'importe dans Tools, page Fleet carrier.")
      return {
        carriers: carriers.map(({ name, position, route }) => {
          const next = route.currentIndex + 1
          return {
            name,
            system: position?.systemName,
            stepsDone: next,
            stepCount: route.steps.length,
            next: route.steps.slice(next, next + (args.count ?? 10)).map(({ step, tritium }) => ({
              system: step.systemName, distanceLy: Math.round(step.distanceLy), mustRestock: step.mustRestock, restockTonnes: step.restockTonnes,
              hasIcyRing: step.hasIcyRing, tritium,
            })),
          }
        }),
      }
    },
  },
]
