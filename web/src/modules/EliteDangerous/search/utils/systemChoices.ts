import { listText } from '@/modules/EliteDangerous/gameTexts/gameText'

// Valeurs proposées dans les listes : celles que Spansh accepte, telles qu'il les écrit.

export const ALLEGIANCES: string[] = [
  'Empire', 'Federation', 'Alliance', 'Independent', 'Pilots Federation', 'Guardian', 'Thargoid',
]
export const FACTION_STATES: string[] = [
  'None', 'Boom', 'Expansion', 'Investment', 'War', 'Civil War', 'Civil Unrest', 'Civil Liberty', 'Election', 'Outbreak', 'Famine', 'Bust',
  'Lockdown', 'Retreat', 'Public Holiday', 'Pirate Attack', 'Terrorist Attack', 'Infrastructure Failure', 'Natural Disaster', 'Drought',
  'Blight',
]
export const GOVERNMENTS: string[] = [
  'Anarchy', 'Communism', 'Confederacy', 'Cooperative', 'Corporate', 'Democracy', 'Dictatorship', 'Feudal', 'Patronage', 'Prison Colony',
  'Theocracy', 'None',
]
export const ECONOMIES: string[] = [
  'Agriculture', 'Colony', 'Extraction', 'High Tech', 'Industrial', 'Military', 'Refinery', 'Service', 'Terraforming', 'Tourism', 'None',
]
export const SECURITIES: string[] = [
  'High', 'Medium', 'Low', 'Anarchy',
]

export const allegianceLabel = (value: string) => listText('allegiance', value)
export const factionStateLabel = (value: string) => listText('faction_state', value)
export const governmentLabel = (value: string) => listText('government', value)
export const economyLabel = (value: string) => listText('economy', value)
export const securityLabel = (value: string) => listText('security', value)
