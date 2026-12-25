import type { AiToolModule } from '@/modules/Core/AiTools/aiTools.types'
import { ALMANAX_AI_TOOLS } from './almanax.aiTools'
import { BANK_AI_TOOLS } from './bank.aiTools'
import { dofusTool } from './dofusGame'
import { DOFUS_AI_PAGES } from './dofusPages'
import { ITEM_AI_TOOLS } from './item.aiTools'
import { WORKSHOP_AI_TOOLS } from './workshop.aiTools'

export const DOFUS_AI_TOOLS: AiToolModule = {
  code: 'dofus',
  tools: [...WORKSHOP_AI_TOOLS, ...ITEM_AI_TOOLS, ...BANK_AI_TOOLS, ...ALMANAX_AI_TOOLS].map(dofusTool),
  pages: DOFUS_AI_PAGES,
}
