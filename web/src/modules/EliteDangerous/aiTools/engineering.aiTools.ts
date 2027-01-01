import type { AiTool } from '@/modules/Core/AiTools/aiTools.types'
import { findByName, matchByName } from '@/modules/Core/AiTools/aiToolNames'
import {
  fetchCrafts, fetchEngineerPlans, fetchShipBlueprints, fetchShoppingLists, fetchWishlist,
} from '@/modules/EliteDangerous/engineering/fetch/engineering.fetch'
import { useEngineeringPlanStore } from '@/modules/EliteDangerous/engineering/store/engineeringPlan.store'
import { useMaterialTradersStore } from '@/modules/EliteDangerous/engineering/store/materialTraders.store'
import type { CraftKey, Readiness, ShoppingList, TradeSide, WishlistLine } from '@/modules/EliteDangerous/engineering/types/engineering.types'
import { remainingSteps } from '@/modules/EliteDangerous/engineering/utils/engineerSteps'
import { engineerWorks } from '@/modules/EliteDangerous/engineering/utils/engineerWorks'
import { craftGroup, craftName } from '@/modules/EliteDangerous/engineering/utils/engineeringLabels'
import { readinessView } from '@/modules/EliteDangerous/engineering/utils/readiness'
import { lineShipLabel } from '@/modules/EliteDangerous/engineering/utils/shipBuild'
import { traderLineLabel } from '@/modules/EliteDangerous/engineering/utils/traderLines'
import { defaultRolls } from '@/modules/EliteDangerous/engineering/utils/wishlistDraft'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { displayName } from '@/modules/EliteDangerous/shared/utils/displayName'
import type { FleetModule, FleetShip } from '@/modules/EliteDangerous/ship/types/ship.types'
import { buildNames, readShips, shipNames } from './ships'
import type { CommanderShips } from './ships'

const SHIP_FILTER = {
  type: 'object',
  properties: { ship: { type: 'string', description: 'Limiter à un vaisseau possédé ou à un projet, par son nom. Absent : toute la wishlist.' } },
  additionalProperties: false,
}
const NO_ROLLS = [0, 0, 0, 0, 0]

async function readShoppingList(commanderFid: string, shipId: number | null, buildId: number | null): Promise<ShoppingList> {
  const list = (await fetchShoppingLists(shipId, buildId)).data.find(candidate => candidate.commanderFid === commanderFid)
  if (!list) throw new Error('Stock inconnu : laisse Tools lire le journal du jeu.')
  return list
}

function lineView(line: WishlistLine, { fleet, builds }: CommanderShips) {
  return { lineId: line.id, ship: lineShipLabel(line, fleet.ships, builds), module: line.target, slot: line.slot, blueprint: line.blueprint, experimental: line.experimental }
}

const rollsView = (line: WishlistLine, rolls = line.rolls) => ({ rollsByGrade: rolls, rolls: line.manualRolls ? 'à la main' : 'automatiques' })

// ready : faisable, au besoin après les échanges ; state : la même phrase que dans l'application, sans abréger ce qui manque.
function stateView(readiness: Readiness | null, lines: WishlistLine[]) {
  if (!readiness) return { ready: false, state: 'Recette absente des données' }
  const { ready, text, detail } = readinessView(readiness, lines)
  return { ready, state: text, ...(detail ? { missing: detail } : {}) }
}

const craftLabel = (craft: CraftKey) => `${craft.target} ${craft.name}${craft.grade === null ? '' : ` grade ${craft.grade}`}`
const tradeSide = (side: TradeSide) => ({ count: side.count, name: displayName(side), grade: side.grade, traderLine: traderLineLabel(side.category) })

// Un projet et un vaisseau peuvent porter le même nom : le vaisseau possédé l'emporte.
function findTarget({ fleet, builds }: CommanderShips, query: string | undefined): { shipId: number | null; buildId: number | null } {
  if (!query) return { shipId: null, buildId: null }
  if (matchByName(fleet.ships, query, shipNames).length > 0) return { shipId: findByName(fleet.ships, query, 'Vaisseau', shipNames).shipId, buildId: null }
  return { shipId: null, buildId: findByName(builds, query, 'Vaisseau ou projet', buildNames).id }
}

interface AddArguments {
  ship?: string
  module: string
  blueprint?: string
  grade?: number
  experimental?: string
}

function findModule(ship: FleetShip, query: string): FleetModule {
  if (!ship.modules) throw new Error('Équipement inconnu : pilote ce vaisseau une fois avec Tools lancé.')
  return findByName(ship.modules.filter(module => module.target !== null), query, 'Module améliorable',
    module => [`${module.name ?? module.item} (${module.slot})`, module.name ?? '', module.nameFr ?? '', module.slot])
}

async function addLine(args: AddArguments) {
  if (!args.blueprint && !args.experimental) throw new Error('Il manque : blueprint ou experimental.')
  const ships = await readShips()
  const blueprints = (await fetchShipBlueprints()).data
  const ship = args.ship ? findByName(ships.fleet.ships, args.ship, 'Vaisseau', shipNames) : null
  const fitted = ship && findModule(ship, args.module)
  const target = fitted?.target ?? findByName([...new Set(blueprints.map(blueprint => blueprint.target))], args.module, 'Type de module', name => [name])
  const find = (query: string | undefined, experimental: boolean) => query
    ? findByName(blueprints.filter(recipe => recipe.target === target && recipe.experimental === experimental), query, experimental ? 'Effet expérimental' : 'Plan', recipe => [recipe.name])
    : null
  const plan = find(args.blueprint, false)
  const rolls = plan ? defaultRolls(plan, fitted, args.grade) : NO_ROLLS
  if (plan && rolls.every(count => count === 0)) throw new Error(`${plan.name} est déjà posé à ce grade sur ce module, ou n'existe pas à ce grade.`)

  const line = {
    commanderFid: ships.fleet.commanderFid, shipId: ship?.shipId ?? null, slot: fitted?.slot ?? null, module: fitted?.item ?? null, target,
    blueprint: plan?.name ?? null, rolls, manualRolls: false, experimental: find(args.experimental, true)?.name ?? null,
  }
  const already = (await fetchWishlist()).data.find(known => known.commanderFid === line.commanderFid && known.shipId === line.shipId
    && known.slot === line.slot && known.target === target && known.buildId === null)
  if (already) throw new Error(`Ce module est déjà dans la wishlist, ligne ${already.id} : retire-la d'abord pour la remplacer.`)
  const added = await useEngineeringPlanStore().addLine(line)
  return { done: 'Ligne ajoutée', line: lineView(added, ships), ...rollsView(added) }
}

async function findLine(lineId: number): Promise<WishlistLine> {
  const line = (await fetchWishlist()).data.find(known => known.id === lineId)
  if (!line) throw new Error(`Aucune ligne ${lineId} : elite_wishlist donne les numéros.`)
  return line
}

// Sans essais donnés : la ligne redevient automatique.
async function setRolls(lineId: number, rolls: number[] | undefined) {
  const [ships, line] = await Promise.all([readShips(), findLine(lineId)])
  const changed = await useEngineeringPlanStore().updateLine(lineId, {
    blueprint: line.blueprint, experimental: line.experimental, rolls: rolls ?? line.rolls, manualRolls: rolls !== undefined,
  })
  return { done: 'Essais modifiés', line: lineView(changed, ships), ...rollsView(changed) }
}

async function removeLine(lineId: number) {
  const [ships, line] = await Promise.all([readShips(), findLine(lineId)])
  await useEngineeringPlanStore().removeLine(lineId)
  return { done: 'Ligne retirée', line: lineView(line, ships) }
}

async function setCraft(query: string, grade: number | undefined, quantity: number) {
  const { fleet } = await readShips()
  const recipes = (await fetchCrafts()).data.filter(recipe => grade === undefined || recipe.grade === grade)
  const recipe = findByName(recipes, query, 'Recette', candidate => [craftLabel(candidate), `${craftGroup(candidate)} ${craftName(candidate)}`])
  await useEngineeringPlanStore().saveCraftWish(fleet.commanderFid, recipe, quantity)
  return { done: quantity === 0 ? 'Recette retirée' : 'Recette enregistrée', craft: craftLabel(recipe), quantity }
}

export const ENGINEERING_AI_TOOLS: AiTool[] = [
  {
    name: 'elite_wishlist',
    title: "Wishlist d'ingénierie",
    description: "Améliorations d'ingénieur voulues par le commandant et matériaux qui manquent, comparés à son stock. rollsByGrade : essais à prévoir du grade 1 au grade 5, automatiques (selon le rang chez l'ingénieur) ou réglés à la main. missingAfterTrades : ce qui manquera encore après les échanges conseillés (elite_material_trades). ready et state : ligne faisable ou non avec le stock et ces échanges ; toutes les lignes prêtes le sont en même temps.",
    readOnly: true,
    inputSchema: {
      type: 'object',
      properties: {
        ...SHIP_FILTER.properties,
        includeOwnedMaterials: { type: 'boolean', description: 'Lister aussi les matériaux déjà réunis. Par défaut, seulement ce qui manque.' },
      },
      additionalProperties: false,
    },
    run: async (args: { ship?: string; includeOwnedMaterials?: boolean }) => {
      const ships = await readShips()
      const { shipId, buildId } = findTarget(ships, args.ship)
      const [shopping, wishlist] = await Promise.all([readShoppingList(ships.fleet.commanderFid, shipId, buildId), fetchWishlist()])
      return {
        commander: ships.fleet.commanderName,
        stockAt: shopping.stockAt,
        lines: shopping.lines.flatMap(({ lineId, topGrade, rolls, engineers, complete, readiness }) => wishlist.data.filter(line => line.id === lineId).map(line => ({
          ...lineView(line, ships), grade: topGrade, ...rollsView(line, rolls), engineersReady: engineers.filter(engineer => engineer.ready).map(engineer => engineer.name), complete,
          ...stateView(readiness, wishlist.data),
        }))),
        crafts: shopping.crafts.map(craft => ({ craft: craftLabel(craft), ...stateView(craft.readiness, wishlist.data) })),
        materials: shopping.materials.filter(material => args.includeOwnedMaterials || material.missing > 0).map(material => ({
          name: displayName(material), family: material.family, grade: material.grade, needed: material.needed, owned: material.owned,
          missing: material.missing, missingAfterTrades: material.uncovered,
        })),
      }
    },
  },
  {
    name: 'elite_material_trades',
    title: 'Échanges chez les courtiers',
    description: 'Échanges de matériaux conseillés chez les courtiers pour toute la wishlist ou un seul vaisseau, avec le seul surplus du commandant : ceux qui finissent un module d’abord. Un courtier par famille ; traderLine : ligne du matériau chez le courtier ; nearestTraders : le plus proche du commandant, distances en al et en secondes-lumière depuis l’étoile.',
    readOnly: true,
    inputSchema: SHIP_FILTER,
    run: async (args: { ship?: string }) => {
      const ships = await readShips()
      const { shipId, buildId } = findTarget(ships, args.ship)
      const shopping = await readShoppingList(ships.fleet.commanderFid, shipId, buildId)
      return {
        stockAt: shopping.stockAt,
        trades: shopping.trades.map(trade => ({ family: trade.family, give: tradeSide(trade.give), receive: tradeSide(trade.receive) })),
        nearestTraders: useMaterialTradersStore().traders,
        stillMissing: shopping.materials.filter(material => material.uncovered > 0).map(material => ({
          name: displayName(material), family: material.family, grade: material.grade, missing: material.uncovered,
        })),
      }
    },
  },
  {
    name: 'elite_engineers_plan',
    title: 'Ingénieurs à voir',
    description: "Ingénieurs à visiter pour la wishlist ou un seul vaisseau, dans l'ordre de passage depuis la position actuelle : un vaisseau après l'autre, les arrêts où un travail est prêt d'abord. Puis ceux à débloquer et comment.",
    readOnly: true,
    inputSchema: SHIP_FILTER,
    run: async (args: { ship?: string }) => {
      const here = useNavigationStore().currentSystem
      const ships = await readShips()
      const [wishlist, plans] = await Promise.all([fetchWishlist(), fetchEngineerPlans(here, findTarget(ships, args.ship))])
      const plan = plans.data.find(candidate => candidate.commanderFid === ships.fleet.commanderFid)
      if (!plan) throw new Error('Ingénieurs inconnus : laisse Tools lire le journal du jeu.')
      const works = (lineIds: number[], crafts: CraftKey[]) => [
        ...wishlist.data.filter(line => lineIds.includes(line.id))
          .map(line => `${lineShipLabel(line, ships.fleet.ships, ships.builds)} : ${line.target}, ${[line.blueprint, line.experimental].filter(Boolean).join(' + ')}`),
        ...crafts.map(craftLabel),
      ]
      const place = (name: string) => {
        const card = plan.engineers.find(engineer => engineer.name === name)
        return { system: card?.system, base: card?.base }
      }
      return {
        from: here?.name ?? 'Sol (position du commandant inconnue)',
        visits: plan.visits.map(visit => ({
          engineer: visit.engineer, ...place(visit.engineer), distanceFromPreviousStopLy: Math.round(visit.distance),
          works: works(visit.lineIds, visit.crafts), readyWorks: visit.ready,
        })),
        unlocks: plan.unlocks.map(unlock => {
          const card = plan.engineers.find(engineer => engineer.name === unlock.engineer)
          const steps = card ? remainingSteps(card, plan.engineers) : []
          return {
            engineer: unlock.engineer, ...place(unlock.engineer),
            steps: steps.length > 0 ? steps : ["Déjà débloqué : monter son rang pour qu'il présente le suivant"],
            opens: works(unlock.lineIds, unlock.crafts),
          }
        }),
      }
    },
  },
  {
    name: 'elite_engineer_works',
    title: "Ce qu'améliorent les ingénieurs",
    description: "Sans nom : modules améliorés par chaque ingénieur et grade maximum. Avec un nom : ses plans, ses effets expérimentaux, et ce qu'il reste à faire pour le débloquer.",
    readOnly: true,
    inputSchema: {
      type: 'object',
      properties: { engineer: { type: 'string', minLength: 1, description: "Nom de l'ingénieur." } },
      additionalProperties: false,
    },
    run: async (args: { engineer?: string }) => {
      const [ships, blueprints, crafts, plans] = await Promise.all([
        readShips(), fetchShipBlueprints(), fetchCrafts(), fetchEngineerPlans(useNavigationStore().currentSystem),
      ])
      const cards = plans.data.find(candidate => candidate.commanderFid === ships.fleet.commanderFid)?.engineers
      if (!cards) throw new Error('Ingénieurs inconnus : laisse Tools lire le journal du jeu.')
      const worksOf = (name: string) => engineerWorks(name, blueprints.data, crafts.data)
      if (!args.engineer) {
        return cards.map(card => ({
          engineer: card.name, onFoot: card.odyssey,
          improves: worksOf(card.name).map(work => work.topGrade === null ? `${work.label} : ${work.plans.map(plan => plan.name).join(', ')}` : `${work.label} G${work.topGrade}`),
        }))
      }
      const card = findByName(cards, args.engineer, 'Ingénieur', candidate => [candidate.name])
      return {
        engineer: card.name, system: card.system, base: card.base, distanceLy: Math.round(card.distance), progress: card.progress, rank: card.rank,
        stepsToUnlock: remainingSteps(card, cards), improves: worksOf(card.name),
      }
    },
  },
  {
    name: 'elite_update_wishlist',
    title: 'Modifier la wishlist',
    description: "Ajoute ou retire une amélioration de la wishlist d'ingénierie, règle ses essais par grade, ou fixe la quantité d'une recette à pied, de synthèse ou de courtier.",
    readOnly: false,
    inputSchema: {
      type: 'object',
      properties: {
        action: { type: 'string', enum: ['add', 'remove', 'setRolls', 'setCraft'], description: 'add : ajouter une amélioration de module, essais automatiques. remove : retirer une ligne. setRolls : régler les essais d\'une ligne. setCraft : quantité d\'une recette.' },
        lineId: { type: 'integer', description: 'remove et setRolls : numéro donné par elite_wishlist.' },
        rollsByGrade: {
          type: 'array', items: { type: 'integer', minimum: 0, maximum: 50 }, minItems: 5, maxItems: 5,
          description: 'setRolls : essais du grade 1 au grade 5, 0 pour un grade non voulu ; la ligne ne suit alors plus le rang. Absent : essais automatiques.',
        },
        ship: { type: 'string', description: 'add : vaisseau possédé à améliorer. Absent : ligne sans vaisseau.' },
        module: { type: 'string', description: 'add : module à améliorer, par son nom (ex. Frame Shift Drive) ou son emplacement.' },
        blueprint: { type: 'string', description: 'add : plan voulu (ex. Increased range).' },
        grade: { type: 'integer', minimum: 1, maximum: 5, description: 'add : grade voulu, 5 par défaut. setCraft : grade de la recette, si elle en a.' },
        experimental: { type: 'string', description: 'add : effet expérimental voulu.' },
        craft: { type: 'string', description: 'setCraft : objet et recette, par leurs noms.' },
        quantity: { type: 'integer', minimum: 0, maximum: 999, description: 'setCraft : quantité voulue ; 0 retire la recette.' },
      },
      required: ['action'],
      additionalProperties: false,
    },
    run: async (args: { action: 'add' | 'remove' | 'setRolls' | 'setCraft'; lineId?: number; rollsByGrade?: number[]; module?: string; craft?: string; quantity?: number } & Omit<AddArguments, 'module'>) => {
      if (args.action === 'remove') {
        if (args.lineId === undefined) throw new Error('Il manque : lineId.')
        return removeLine(args.lineId)
      }
      if (args.action === 'setRolls') {
        if (args.lineId === undefined) throw new Error('Il manque : lineId.')
        return setRolls(args.lineId, args.rollsByGrade)
      }
      if (args.action === 'setCraft') {
        if (!args.craft || args.quantity === undefined) throw new Error('Il manque : craft ou quantity.')
        return setCraft(args.craft, args.grade, args.quantity)
      }
      if (!args.module) throw new Error('Il manque : module.')
      return addLine({ ship: args.ship, module: args.module, blueprint: args.blueprint, grade: args.grade, experimental: args.experimental })
    },
  },
]
