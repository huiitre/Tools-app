import { reactive } from 'vue'
import { bareSymbolOf } from '@/modules/EliteDangerous/journal/stockLines'

// Textes du jeu dans la langue affichée, par code : lus en base au lancement, complétés par le journal.
// Hors de Pinia : les libellés sont aussi demandés par des fonctions pures et par les overlays, qui n'ont pas de store.
const texts = reactive(new Map<string, string>())

export function setGameTexts(entries: Record<string, string>): void {
  for (const [key, text] of Object.entries(entries)) texts.set(key, text)
}

// Textes d'une ou plusieurs listes, à joindre aux données d'un overlay (autre process).
export function gameTextsOf(...lists: string[]): Record<string, string> {
  return Object.fromEntries([...texts].filter(([key]) => lists.some(list => key.startsWith(`${list}.`))))
}

// Code du journal (« special_fsd_heavy », « $Codex_Ent_Stratum_07_Name; ») ; null si son texte n'est pas connu.
export const gameText = (code: string): string | null => texts.get(bareSymbolOf(code)) ?? null

// Valeur d'une liste de Tools (« planet », « Icy body ») ; la valeur telle quelle si son texte n'est pas connu.
export const listText = (list: string, value: string): string => texts.get(`${list}.${value.toLowerCase()}`) ?? value
