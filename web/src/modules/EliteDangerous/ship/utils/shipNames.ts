import { listText } from '@/modules/EliteDangerous/gameTexts/gameText'

// Nom d'un vaisseau à partir de son symbole du journal (Loadout.Ship) ; inconnu en base : son symbole tel quel.
export const shipTypeLabel = (symbol: string): string => listText('ship', symbol)
