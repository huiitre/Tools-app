import type { AiPage, AiPageItem } from '@/modules/Core/AiTools/aiTools.types'
import { requireRetro } from './bank.aiTools'
import { selectedGame } from './dofusGame'
import { findWorkshop } from './workshop.aiTools'

async function openWorkshop(name: string): Promise<AiPageItem> {
  await selectedGame()
  const workshop = await findWorkshop(name)
  return { label: workshop.name, route: 'dofus-workshop-detail', params: { workshopId: String(workshop.id) } }
}

export const DOFUS_AI_PAGES: AiPage[] = [
  { name: 'dofus_workshops', description: "liste des ateliers ; item : le nom d'un atelier, pour l'ouvrir.", route: 'dofus-workshop-list', findItem: openWorkshop },
  { name: 'dofus_catalogue', description: 'catalogue des objets ; item : le texte à y chercher.', route: 'dofus-catalogue', findItem: async text => ({ label: text, query: { q: text.trim() } }) },
  { name: 'dofus_almanax', description: "calendrier de l'almanax.", route: 'dofus-almanax' },
  { name: 'dofus_bank', description: 'banque, Dofus Retro seulement.', route: 'dofus-bankmanagement', check: requireRetro },
]
