import type { AiToolModule } from '@/modules/Core/AiTools/aiTools.types'
import { BODY_SEARCH_AI_TOOLS } from './bodySearch.aiTools'
import { ENGINEERING_AI_TOOLS } from './engineering.aiTools'
import { EXOBIOLOGY_AI_TOOLS } from './exobiology.aiTools'
import { ELITE_AI_PAGES } from './elitePages'
import { FLEET_CARRIER_AI_TOOLS } from './fleetCarrier.aiTools'
import { ITINERARY_AI_TOOLS } from './itinerary.aiTools'
import { MISSION_AI_TOOLS } from './missions.aiTools'
import { SHIP_BUILD_AI_TOOLS } from './shipBuild.aiTools'
import { SYSTEM_SEARCH_AI_TOOLS } from './systemSearch.aiTools'
import { TRAVEL_AI_TOOLS } from './travel.aiTools'

export const ELITE_AI_TOOLS: AiToolModule = {
  code: 'elite_dangerous',
  tools: [
    ...ITINERARY_AI_TOOLS, ...BODY_SEARCH_AI_TOOLS, ...SYSTEM_SEARCH_AI_TOOLS, ...TRAVEL_AI_TOOLS, ...ENGINEERING_AI_TOOLS, ...SHIP_BUILD_AI_TOOLS, ...FLEET_CARRIER_AI_TOOLS, ...EXOBIOLOGY_AI_TOOLS, ...MISSION_AI_TOOLS,
  ],
  pages: ELITE_AI_PAGES,
}
