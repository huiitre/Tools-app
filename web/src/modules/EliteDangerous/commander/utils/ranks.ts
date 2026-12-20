import type { RankKind } from '@/modules/EliteDangerous/commander/types/commander.types'

// Noms des rangs (anglais, ceux du jeu) par échelle, repris d'Elite Nexus.

const ELITE = ['Elite', 'Elite I', 'Elite II', 'Elite III', 'Elite IV', 'Elite V']

const LADDERS: Record<RankKind, string[]> = {
  Combat: ['Harmless', 'Mostly Harmless', 'Novice', 'Competent', 'Expert', 'Master', 'Dangerous', 'Deadly', ...ELITE],
  Trade: ['Penniless', 'Mostly Penniless', 'Peddler', 'Dealer', 'Merchant', 'Broker', 'Entrepreneur', 'Tycoon', ...ELITE],
  Explore: ['Aimless', 'Mostly Aimless', 'Scout', 'Surveyor', 'Trailblazer', 'Pathfinder', 'Ranger', 'Pioneer', ...ELITE],
  Soldier: ['Defenceless', 'Mostly Defenceless', 'Rookie', 'Soldier', 'Gunslinger', 'Warrior', 'Gladiator', 'Deadeye', ...ELITE],
  Exobiologist: ['Directionless', 'Mostly Directionless', 'Compiler', 'Collector', 'Cataloguer', 'Taxonomist', 'Ecologist', 'Geneticist', ...ELITE],
  Empire: ['None', 'Outsider', 'Serf', 'Master', 'Squire', 'Knight', 'Lord', 'Baron', 'Viscount', 'Count', 'Earl', 'Marquis', 'Duke', 'Prince', 'King'],
  Federation: ['None', 'Recruit', 'Cadet', 'Midshipman', 'Petty Officer', 'Chief Petty Officer', 'Warrant Officer', 'Ensign', 'Lieutenant', 'Lt. Commander', 'Post Commander', 'Post Captain', 'Rear Admiral', 'Vice Admiral', 'Admiral'],
  CQC: ['Helpless', 'Mostly Helpless', 'Amateur', 'Semi Professional', 'Professional', 'Champion', 'Hero', 'Legend', ...ELITE],
}

export const RANK_KINDS: RankKind[] = ['Explore', 'Exobiologist', 'Combat', 'Trade', 'Soldier', 'CQC', 'Federation', 'Empire']

// Échelles mises en avant sur le tableau de bord.
export const MAIN_RANK_KINDS: RankKind[] = ['Explore', 'Exobiologist']

export const RANK_KIND_LABELS: Record<RankKind, string> = {
  Explore: 'Exploration',
  Exobiologist: 'Exobiologiste',
  Combat: 'Combat',
  Trade: 'Commerce',
  Soldier: 'Mercenaire',
  CQC: 'CQC',
  Federation: 'Fédération',
  Empire: 'Empire',
}

export function rankName(kind: RankKind, rank: number): string {
  return LADDERS[kind][rank] ?? '?'
}

export function isTopRank(kind: RankKind, rank: number): boolean {
  return rank >= LADDERS[kind].length - 1
}
