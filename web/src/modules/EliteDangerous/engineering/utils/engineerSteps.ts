import { displayName } from '@/modules/EliteDangerous/shared/utils/displayName'
import type { EngineerCard } from '../types/engineering.types'

// Prochaine étape avec un ingénieur, telle que l'API la donne.
export const ENGINEER_STEPS = { discover: 'DISCOVER', meet: 'MEET', unlock: 'UNLOCK', done: 'DONE', barred: 'BARRED' }

interface EngineerText {
  meeting: string
  unlock?: string
}

// Conditions du jeu en français (données de référence en anglais) ; unlock absent : il demande des objets, listés par l'API.
// Pour un ingénieur à pied, unlock est le service qui fait connaître le suivant.
const TEXTS: Record<string, EngineerText> = {
  'Bill Turner': { meeting: 'Être ami avec l\'Alliance, et allié avec Alioth Independents pour le permis d\'Alioth' },
  'Broo Tarquin': { meeting: 'Rang de combat Compétent ou plus' },
  'Chloe Sedesi': { meeting: 'S\'être éloigné de 5 000 al de son point de départ' },
  'Colonel Bris Dekker': { meeting: 'Être ami avec la Fédération', unlock: 'Remettre 1 000 000 ou 10 000 000 CR de bons de combat fédéraux' },
  'Didi Vatermann': { meeting: 'Rang de commerce Marchand ou plus' },
  'Elvira Martuuk': { meeting: 'S\'être éloigné de 300 al de son point de départ' },
  'Etienne Dorn': { meeting: 'Rang de commerce Négociant ou plus' },
  'Felicity Farseer': { meeting: 'Rang d\'exploration Éclaireur ou plus' },
  'Hera Tani': { meeting: 'Rang Outsider ou plus dans l\'Empire' },
  'Juri Ishmaak': { meeting: 'Avoir gagné plus de 50 bons de combat', unlock: 'Remettre 100 000 ou 1 000 000 CR de bons de combat' },
  'Lei Cheung': { meeting: 'Avoir commercé dans plus de 50 marchés' },
  'Liz Ryder': { meeting: 'Être cordial ou ami avec Eurybia Blue Mafia' },
  'Lori Jameson': { meeting: 'Rang de combat Dangereux ou plus' },
  'Marco Qwent': { meeting: 'Être invité par Sirius Corporation' },
  'Marsha Hicks': { meeting: 'Rang d\'exploration Surveyor ou plus', unlock: 'Miner soi-même 10 unités d\'osmium' },
  'Mel Brandon': { meeting: 'Être invité par le Colonia Council', unlock: 'Remettre 100 000 CR de primes' },
  'Petra Olmanova': { meeting: 'Rang de combat Expert ou plus' },
  'Professor Palin': { meeting: 'S\'être éloigné de 5 000 al de son point de départ' },
  'Ram Tah': { meeting: 'Rang d\'exploration Surveyor ou plus' },
  'Selene Jean': { meeting: 'Avoir miné au moins 500 tonnes de minerai' },
  'The Dweller': { meeting: 'Avoir utilisé au moins 5 marchés noirs', unlock: 'Payer 500 000 CR' },
  'The Sarge': { meeting: 'Rang Midshipman ou plus dans la marine fédérale' },
  'Tiana Fortune': { meeting: 'Être ami avec l\'Empire' },
  'Tod \'The Blaster\' McQuinn': { meeting: 'Avoir gagné plus de 15 primes', unlock: 'Remettre 100 000 CR de primes' },
  'Zacariah Nemo': { meeting: 'Être invité par Party of Yoru' },
  'Baltanos': { meeting: 'Être ami avec le Colonia Council', unlock: 'fournir 10 données Faction Associates' },
  'Domino Green': { meeting: 'Voyager sur 100 al en navette', unlock: 'fournir 5 Push' },
  'Eleanor Bresa': { meeting: 'Visiter 5 colonies du système Colonia', unlock: 'fournir 10 Digital Designs' },
  'Hero Ferrari': { meeting: 'Terminer 10 zones de conflit au sol', unlock: 'fournir 15 Settlement Defence Plans' },
  'Jude Navarro': { meeting: 'Terminer 10 missions de remise en service', unlock: 'fournir 5 Genetic Repair Meds' },
  'Kit Fowler': { meeting: 'Vendre 10 Opinion Polls à des barmans', unlock: 'fournir 5 Surveillance Equipment' },
  'Oden Geiger': { meeting: 'Vendre à des barmans 20 Biological Sample, Employee Genetic Data et Genetic Research au total' },
  'Rosa Dayette': { meeting: 'Vendre 10 Culinary Recipes ou Cocktail Recipes à des stations de Colonia', unlock: 'fournir 10 Manufacturing Instructions' },
  'Terra Velasquez': { meeting: 'Terminer 6 missions de vol discret', unlock: 'fournir 15 Financial Projections' },
  'Uma Laszlo': { meeting: 'Être inamical ou pire avec Sirius Corporation' },
  'Wellington Beck': { meeting: 'Vendre à des barmans 25 Multimedia Entertainment, Classic Entertainment et Cat Media au total', unlock: 'fournir 5 Insight Entertainment Suite' },
  'Yarden Bond': { meeting: 'Vendre 8 Smear Campaign Plans à des barmans' },
  'Yi Shen': { meeting: 'Rendre les services demandés par Baltanos, Eleanor Bresa et Rosa Dayette' },
}

const numberFormat = new Intl.NumberFormat('fr-FR')

function meetingText(card: EngineerCard): string {
  return TEXTS[card.name]?.meeting ?? card.meeting ?? 'Condition inconnue'
}

function unlockText(card: EngineerCard): string {
  const text = TEXTS[card.name]?.unlock
  if (text) return text
  if (card.unlockItems.length === 0) return card.unlock ?? 'Condition inconnue'
  return card.unlockItems
    .map(item => `Fournir ${numberFormat.format(item.needed)} ${displayName(item)} (${numberFormat.format(item.owned)} à bord)`)
    .join(', ')
}

// Comment en entendre parler ; un ingénieur à pied est présenté par un autre contre un service.
function discoveryText(card: EngineerCard, cards: EngineerCard[]): string {
  if (!card.odyssey) return `Atteindre le rang 3 ou 4 chez ${card.referrers.join(' ou ')}`
  return card.referrers.map((name) => {
    const referrer = cards.find(candidate => candidate.name === name)
    return referrer ? `${name} : ${unlockText(referrer)}` : name
  }).join(' ; ')
}

// Ce qu'il reste à faire pour débloquer un ingénieur, dans l'ordre ; vide s'il l'est déjà.
export function remainingSteps(card: EngineerCard, cards: EngineerCard[]): string[] {
  const last = card.odyssey ? 'Aller le voir' : unlockText(card)
  switch (card.step) {
    case ENGINEER_STEPS.done: return []
    case ENGINEER_STEPS.barred: return ['Accès refusé']
    case ENGINEER_STEPS.unlock: return [last]
    case ENGINEER_STEPS.meet: return [meetingText(card), last]
    default: return [discoveryText(card, cards), meetingText(card), last]
  }
}

export function distanceLabel(lightYears: number): string {
  return `${numberFormat.format(Math.round(lightYears))} al`
}
