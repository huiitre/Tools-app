import type { ControlledState, PowerplayObjective, StationService } from '../types/powerplay.types'

// Stations montrées avec les systèmes : vendeurs de marchandises rares, ou acheteurs de marchandises à bas prix.
export type TaskMarket = 'RARE_GOODS' | 'CHEAP_GOODS'

// Passage par le contact d'un système de sa Puissance, avant ou après la tâche. states : états acceptés, tous si vide.
export interface ContactStop {
  when: 'BEFORE' | 'AFTER'
  label: string
  states: ControlledState[]
}

export interface PowerplayTask {
  code: string
  label: string
  // Où la tâche rapporte des mérites.
  objectives: PowerplayObjective[]
  // Faux : aucune source ne dit dans quels systèmes, les trois objectifs restent proposés.
  confirmed: boolean
  // Objectifs vérifiés en jeu : des mérites reçus juste après l'action, dans le journal d'un joueur.
  verifiedFor?: PowerplayObjective[]
  // label repris de l'écran du jeu ; absent : nom à nous.
  inGame?: boolean
  hint: string
  market?: TaskMarket
  // Ce qu'on fait dans les systèmes trouvés, en détail si tout doit se faire dans le même.
  action: string
  details?: string[]
  warning?: string
  // Service exigé dans les systèmes trouvés, selon l'objectif.
  service?: (objective: PowerplayObjective) => StationService | null
  contact?: (objective: PowerplayObjective) => ContactStop | null
  avoidAnarchy?: boolean
  // Bases au sol écartées.
  inSpace?: boolean
}

export interface PowerplayTaskGroup {
  label: string
  tasks: PowerplayTask[]
}

const ALL: PowerplayObjective[] = ['REINFORCEMENT', 'ACQUISITION', 'UNDERMINING']

const MARKET = (): StationService => 'Market'
const CONTACT = (): StationService => 'PowerContact'

// Règles recoupées le 31/12/2026 : guide NEWP, PowerPlay Assistant, Inara. Le jeu ne les donne pas dans son journal.
export const TASK_GROUPS: PowerplayTaskGroup[] = [
  {
    label: 'Combat',
    tasks: [
      {
        code: 'BOUNTIES', label: 'Chasser les primes', objectives: ['REINFORCEMENT', 'ACQUISITION'], confirmed: true, hint: 'Vaisseaux recherchés, dans les sites d\'extraction ou aux balises de navigation. Impossible dans un système en anarchie.',
        action: 'Chasser les primes', avoidAnarchy: true,
      },
      {
        code: 'POWER_KILLS', label: 'Tuer des membres d\'autres Puissances', objectives: ALL, confirmed: true, hint: 'Entraîne primes et amendes, sauf en anarchie.',
        action: 'Combattre',
      },
      {
        code: 'CONFLICT_ZONES', label: 'Zones de conflit de Puissance', objectives: ['ACQUISITION'], confirmed: true, hint: 'Système inoccupé que plusieurs Puissances se disputent.',
        action: 'Combattre',
      },
      {
        code: 'STRONGHOLD_CARRIER', label: 'Attaquer un porte-vaisseaux de bastion', objectives: ['UNDERMINING'], confirmed: true, hint: 'Dans certains systèmes Défendus des autres Puissances. Tools ne sait pas lesquels en ont un.',
        action: 'Attaquer',
      },
      {
        code: 'CRIMES', label: 'Commettre des crimes', objectives: ['UNDERMINING'], confirmed: true, verifiedFor: ['UNDERMINING'], hint: 'Surtout les meurtres. Entraîne primes et amendes.',
        action: 'Commettre les crimes',
      },
      {
        code: 'OPERATIONS', label: 'Opérations en escouade', objectives: ['UNDERMINING'], confirmed: true, hint: 'En mode Powerplay, jusqu\'à quatre joueurs. Odyssey seulement.',
        action: 'Faire l\'opération',
      },
    ],
  },
  {
    label: 'Commerce et minage',
    tasks: [
      {
        code: 'RARE_GOODS', label: 'Vendre des marchandises rares', objectives: ALL, confirmed: false, verifiedFor: ['ACQUISITION'], market: 'RARE_GOODS', hint: 'Pour la mission, le vendeur le plus proche suffit. Acheter à environ 200 al rapporte plus de crédits. Ne pas passer par un fleet carrier.',
        action: 'Vendre', service: MARKET,
      },
      {
        code: 'CHEAP_GOODS', label: 'Inonder le marché à bas prix', objectives: ['UNDERMINING'], confirmed: true, market: 'CHEAP_GOODS', hint: 'Vendre en quantité des marchandises à 500 cr ou moins.',
        action: 'Vendre', service: MARKET,
      },
      {
        code: 'PROFIT_TRADE', label: 'Commerce à gros profit', objectives: ALL, confirmed: false, hint: 'Au moins 40 % de profit. Les mérites comptent dans le système de vente.',
        action: 'Vendre', service: MARKET,
      },
      {
        code: 'MINING', label: 'Vendre du minerai', objectives: ALL, confirmed: true, hint: 'Sape : miné dans le système de vente. Renforcement : miné n\'importe où. Acquisition : provenance exigée non confirmée.',
        action: 'Vendre', service: MARKET,
      },
      {
        code: 'POWER_GOODS', label: 'Transportez des marchandises énergétiques', inGame: true, objectives: ALL, confirmed: true, verifiedFor: ['ACQUISITION', 'UNDERMINING'], hint: 'Marchandises de Puissance, à prendre au contact de Puissance d\'un système Défendu, ou Consolidé pour l\'acquisition seulement. Une marchandise différente par objectif.',
        action: 'Livrer', service: CONTACT,
        contact: objective => ({ when: 'BEFORE', label: 'Prendre la marchandise', states: objective === 'ACQUISITION' ? ['Fortified', 'Stronghold'] : ['Stronghold'] }),
      },
    ],
  },
  {
    label: 'Exploration et scans',
    tasks: [
      {
        code: 'CARTOGRAPHY', label: 'Vendre des données d\'exploration', objectives: ['REINFORCEMENT'], confirmed: true, hint: 'À la Cartographie universelle d\'une station du système.',
        action: 'Vendre les données', service: () => 'Cartographics',
      },
      {
        code: 'EXOBIOLOGY', label: 'Vendre des données d\'exobiologie', objectives: ['REINFORCEMENT'], confirmed: true, hint: 'Chez Vista Genomics, dans une station du système.',
        action: 'Vendre les données', service: () => 'VistaGenomics',
      },
      {
        code: 'SHIP_SCANS', label: 'Analysez vaisseaux et sillages', inGame: true, objectives: ALL, confirmed: false, verifiedFor: ['REINFORCEMENT'], hint: 'En supercruise, près d\'une station ou d\'une balise.',
        action: 'Scanner', service: MARKET, inSpace: true,
      },
      {
        code: 'MEGASHIPS', label: 'Scanner des mégaships', objectives: ['REINFORCEMENT', 'UNDERMINING'], confirmed: true, hint: 'Avec le scanner de liaison de données : le mégaship, puis son journal de bord. Tools ne connaît pas leur position.',
        action: 'Scanner',
      },
      {
        code: 'HOLOSCREENS', label: 'Piratez des écrans holographiques publicitaires', inGame: true, objectives: ALL, confirmed: true, hint: 'Avec un drone de reconnaissance. Impossible en anarchie. En renforcement, seulement si l\'écran affiche une autre Puissance.',
        action: 'Pirater', service: MARKET, inSpace: true, avoidAnarchy: true,
      },
    ],
  },
  {
    label: 'Aide',
    tasks: [
      {
        code: 'AID_MISSIONS', label: 'Missions d\'aide et de dons', objectives: ALL, confirmed: false, verifiedFor: ['UNDERMINING'], hint: 'Missions humanitaires et de soutien, dons compris.',
        action: 'Faire les missions',
      },
      {
        code: 'SALVAGE', label: 'Récupérez des cargaisons', inGame: true, objectives: ALL, confirmed: false, verifiedFor: ['REINFORCEMENT'], hint: 'Boîtes noires et débris d\'épave, à rendre au contact « Recherche et sauvetage », pas au contact de Puissance.',
        action: 'Choisir un système et tout y faire',
        details: [
          'Ramasse les boîtes noires et les débris aux «\u00a0Signatures d\'épave de puissance\u00a0» du système.',
          'Rends-les à la station indiquée, dans ce même système, au contact «\u00a0Recherche et sauvetage\u00a0».',
        ],
        warning: 'Ramassés dans un autre système, ils ne comptent pas.', service: () => 'SearchRescue',
      },
    ],
  },
  {
    label: 'À pied',
    tasks: [
      {
        code: 'POWER_DATA', label: 'Télécharger des données de Puissance', objectives: ALL, confirmed: true, hint: 'Dans une base du système. À rendre sur place en renforcement, sinon dans un système de ta Puissance.',
        action: 'Télécharger les données',
        service: objective => (objective === 'REINFORCEMENT' ? 'PowerContact' : null),
        contact: objective => (objective === 'REINFORCEMENT' ? null : { when: 'AFTER', label: 'Rendre les données', states: [] }),
      },
      {
        code: 'POWER_CONTAINERS', label: 'Prendre des marchandises de Puissance', objectives: ['ACQUISITION', 'UNDERMINING'], confirmed: true, hint: 'Dans les conteneurs verrouillés des bases, à rendre au contact de Puissance d\'une station. Les sources ne disent pas dans quels systèmes : ceux de ta Puissance sont proposés.',
        action: 'Prendre la marchandise',
        contact: () => ({ when: 'AFTER', label: 'Rendre la marchandise', states: [] }),
      },
      {
        code: 'MALWARE', label: 'Distribution de programmes malveillants d\'alimentation', inGame: true, objectives: ['REINFORCEMENT', 'UNDERMINING'], confirmed: true, hint: 'Logiciel à prendre au contact de Puissance, puis à déposer dans une base au sol : « injection » en renforcement, « tracker » en sape. Peut déclencher l\'alarme.',
        action: 'Déposer le logiciel',
        contact: () => ({ when: 'BEFORE', label: 'Prendre le logiciel', states: [] }),
      },
      {
        code: 'REBOOT_MISSIONS', label: 'Missions de remise en service', objectives: ALL, confirmed: false, hint: 'Remettre en marche une base à l\'arrêt.',
        action: 'Remettre la base en service',
      },
    ],
  },
]

const TASKS = TASK_GROUPS.flatMap(group => group.tasks)

export const findTask = (code: string | null): PowerplayTask | null => TASKS.find(task => task.code === code) ?? null
