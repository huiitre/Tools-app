// Valeurs proposées dans les listes : celles que Spansh accepte, telles qu'il les écrit, avec leur libellé français.

const ALLEGIANCE_LABELS: Record<string, string> = {
  Empire: 'Empire',
  Federation: 'Fédération',
  Alliance: 'Alliance',
  Independent: 'Indépendant',
  'Pilots Federation': 'Fédération des pilotes',
  Guardian: 'Gardiens',
  Thargoid: 'Thargoïdes',
}

const FACTION_STATE_LABELS: Record<string, string> = {
  None: 'Aucun état',
  Boom: 'Essor',
  Expansion: 'Expansion',
  Investment: 'Investissement',
  War: 'Guerre',
  'Civil War': 'Guerre civile',
  'Civil Unrest': 'Troubles civils',
  'Civil Liberty': 'Libertés civiles',
  Election: 'Élection',
  Outbreak: 'Épidémie',
  Famine: 'Famine',
  Bust: 'Récession',
  Lockdown: 'Confinement',
  Retreat: 'Retraite',
  'Public Holiday': 'Jour férié',
  'Pirate Attack': 'Attaque de pirates',
  'Terrorist Attack': 'Attaque terroriste',
  'Infrastructure Failure': "Panne d'infrastructure",
  'Natural Disaster': 'Catastrophe naturelle',
  Drought: 'Sécheresse',
  Blight: 'Maladie des cultures',
}

const GOVERNMENT_LABELS: Record<string, string> = {
  Anarchy: 'Anarchie',
  Communism: 'Communisme',
  Confederacy: 'Confédération',
  Cooperative: 'Coopérative',
  Corporate: 'Entreprise',
  Democracy: 'Démocratie',
  Dictatorship: 'Dictature',
  Feudal: 'Féodal',
  Patronage: 'Patronage',
  'Prison Colony': 'Colonie pénitentiaire',
  Theocracy: 'Théocratie',
  None: 'Aucun',
}

const ECONOMY_LABELS: Record<string, string> = {
  Agriculture: 'Agriculture',
  Colony: 'Colonie',
  Extraction: 'Extraction',
  'High Tech': 'Haute technologie',
  Industrial: 'Industrie',
  Military: 'Militaire',
  Refinery: 'Raffinerie',
  Service: 'Services',
  Terraforming: 'Terraformation',
  Tourism: 'Tourisme',
  None: 'Aucune',
}

const SECURITY_LABELS: Record<string, string> = {
  High: 'Élevée',
  Medium: 'Moyenne',
  Low: 'Faible',
  Anarchy: 'Anarchie',
}

export const ALLEGIANCES = Object.keys(ALLEGIANCE_LABELS)
export const FACTION_STATES = Object.keys(FACTION_STATE_LABELS)
export const GOVERNMENTS = Object.keys(GOVERNMENT_LABELS)
export const ECONOMIES = Object.keys(ECONOMY_LABELS)
export const SECURITIES = Object.keys(SECURITY_LABELS)

export const allegianceLabel = (value: string) => ALLEGIANCE_LABELS[value] ?? value
export const factionStateLabel = (value: string) => FACTION_STATE_LABELS[value] ?? value
export const governmentLabel = (value: string) => GOVERNMENT_LABELS[value] ?? value
export const economyLabel = (value: string) => ECONOMY_LABELS[value] ?? value
export const securityLabel = (value: string) => SECURITY_LABELS[value] ?? value
