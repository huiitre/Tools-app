import type { AiTool } from '@/modules/Core/AiTools/aiTools.types'
import { findByName, matchByName } from '@/modules/Core/AiTools/aiToolNames'
import { fetchShipBlueprints } from '@/modules/EliteDangerous/engineering/fetch/engineering.fetch'
import { evaluateBuild, fetchFleetShip, fetchModuleSellers, fetchSlotModules, fetchStockShip } from '@/modules/EliteDangerous/engineering/fetch/outfitting.fetch'
import { useShipBuildsStore } from '@/modules/EliteDangerous/engineering/store/shipBuilds.store'
import type { BuildEngineering, BuildModule } from '@/modules/EliteDangerous/engineering/types/outfitting.types'
import { modulesToBuy, sellerLines, shipToBuy, unsoldItems, wantedModule, wantedShip, type WantedItem } from '@/modules/EliteDangerous/engineering/utils/moduleSellers'
import { newModules } from '@/modules/EliteDangerous/engineering/utils/newModules'
import { moduleVariant, modulesOf, sourceShipOf, withSlot } from '@/modules/EliteDangerous/engineering/utils/shipBuild'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { displayName } from '@/modules/EliteDangerous/shared/utils/displayName'
import { useVisitsStore } from '@/modules/EliteDangerous/search/store/visits.store'
import { useModuleStorageStore } from '@/modules/EliteDangerous/ship/store/moduleStorage.store'
import { shipTypeLabel } from '@/modules/EliteDangerous/ship/utils/shipNames'
import { buildNames, findSheet, fittedLabel, readShips, sheetView, shipLabel, slotsView } from './ships'

const ANY_SHIP = { type: 'string', minLength: 1, description: 'Projet, vaisseau possédé ou vaisseau du jeu.' }
const SLOT = { type: 'string', pattern: '^[A-Za-z0-9_]+$', description: 'Emplacement, tel que rendu par elite_ship_builds (ex. FrameShiftDrive, Slot01_Size6).' }
const DEFAULT_GRADE = 5
// Un emplacement optionnel accepte plusieurs centaines de modules.
const LISTED_MODULES = 60

interface SlotChange {
  slot: string
  module?: string
  empty?: boolean
  blueprint?: string
  grade?: number
  experimental?: string
}

// Ce qui n'est pas demandé garde sa valeur actuelle ; l'ensemble devient une amélioration à faire.
async function engineeringFor(change: SlotChange, target: string | null, current: BuildEngineering | null): Promise<BuildEngineering> {
  if (!target) throw new Error(`Le module de ${change.slot} ne s'améliore pas chez les ingénieurs.`)
  const recipes = (await fetchShipBlueprints()).data.filter(recipe => recipe.target === target)
  const find = (query: string, experimental: boolean) =>
    findByName(recipes.filter(recipe => recipe.experimental === experimental), query, experimental ? 'Effet expérimental' : 'Plan', recipe => [recipe.name]).name
  const blueprint = change.blueprint ? find(change.blueprint, false) : current?.blueprint ?? null
  const grade = blueprint === null ? 0 : change.grade ?? (change.blueprint ? DEFAULT_GRADE : current?.grade ?? DEFAULT_GRADE)
  const plan = recipes.find(recipe => !recipe.experimental && recipe.name === blueprint)
  if (plan && !plan.grades.some(entry => entry.grade === grade)) throw new Error(`Le plan ${plan.name} n'a pas de grade ${grade}.`)
  return { blueprint, grade, experimental: change.experimental ? find(change.experimental, true) : current?.experimental ?? null, modifiers: null }
}

async function applyChange(change: SlotChange, ship: string, modules: BuildModule[]): Promise<BuildModule[]> {
  // L'API refuse un emplacement que ce vaisseau n'a pas.
  const choices = (await fetchSlotModules(ship, change.slot)).data
  if (change.empty) return withSlot(modules, change.slot, null, null)
  const current = modules.find(entry => entry.slot === change.slot)
  const key = change.module
    ? findByName(choices, change.module, `Module pour ${change.slot}`, module => [fittedLabel(module), `${displayName(module)} ${moduleVariant(module)}`]).key
    : current?.module
  if (!key) throw new Error(`L'emplacement ${change.slot} est vide : indique un module.`)
  const kept = key === current?.module ? current.engineering : null
  const improved = change.blueprint !== undefined || change.grade !== undefined || change.experimental !== undefined
  const target = choices.find(module => module.key === key)?.target ?? null
  return withSlot(modules, change.slot, key, improved ? await engineeringFor(change, target, kept) : kept)
}

export const SHIP_BUILD_AI_TOOLS: AiTool[] = [
  {
    name: 'elite_ship_builds',
    title: 'Projets de vaisseau',
    description: 'Sans nom : projets de vaisseau et vaisseaux possédés. Avec un nom : équipement complet et fiche chiffrée (saut, vitesse, boucliers, coque, armes, énergie, prix).',
    readOnly: true,
    inputSchema: { type: 'object', properties: { name: ANY_SHIP }, additionalProperties: false },
    run: async (args: { name?: string }) => {
      const ships = await readShips()
      if (args.name) {
        const found = await findSheet(ships, args.name)
        return { ...sheetView(found), slots: slotsView(found.sheet) }
      }
      return {
        projects: ships.builds.map((build) => {
          const source = sourceShipOf(build, ships.fleet.ships)
          return { name: build.name, ship: shipTypeLabel(build.ship), copyOf: source ? shipLabel(source) : undefined, updatedAt: build.updatedAt }
        }),
        // equipmentKnown faux : vaisseau vu au hangar mais jamais piloté avec Tools lancé.
        ownedShips: ships.fleet.ships.map(ship => ({ name: shipLabel(ship), equipmentKnown: ship.modules !== null })),
      }
    },
  },
  {
    name: 'elite_compare_ships',
    title: 'Comparer deux ou trois vaisseaux',
    description: 'Fiches chiffrées de deux ou trois vaisseaux côte à côte : projets, vaisseaux possédés ou vaisseaux neufs du jeu.',
    readOnly: true,
    inputSchema: { type: 'object', properties: { first: ANY_SHIP, second: ANY_SHIP, third: ANY_SHIP }, required: ['first', 'second'], additionalProperties: false },
    run: async (args: { first: string; second: string; third?: string }) => {
      const ships = await readShips()
      const [first, second, third] = await Promise.all([
        findSheet(ships, args.first),
        findSheet(ships, args.second),
        args.third ? findSheet(ships, args.third) : null,
      ])
      return { first: sheetView(first), second: sheetView(second), third: third ? sheetView(third) : undefined }
    },
  },
  {
    name: 'elite_module_sellers',
    title: "Où acheter les modules d'un projet, et son vaisseau",
    description: "Stations où acheter les modules d'un projet que le vaisseau de départ n'a pas et qui ne sont pas en réserve, avec le vaisseau si le projet part d'un vaisseau d'usine : celles qui vendent tout, sinon la plus proche pour chaque achat, avec ce que chacune vend. permitRequired : le jeu refuse d'y aller sans le permis du système. Distances en al depuis le commandant et en secondes-lumière depuis l'étoile.",
    readOnly: true,
    inputSchema: {
      type: 'object',
      properties: { project: { type: 'string', minLength: 1, description: 'Nom du projet de vaisseau.' } },
      required: ['project'],
      additionalProperties: false,
    },
    run: async (args: { project: string }) => {
      const from = useNavigationStore().currentSystem
      if (!from) throw new Error('Position du commandant inconnue : laisse Tools lire le journal du jeu.')
      const { fleet, builds } = await readShips()
      const build = findByName(builds, args.project, 'Projet', buildNames)
      const source = sourceShipOf(build, fleet.ships)
      const [sheet, start] = await Promise.all([
        evaluateBuild(build.ship, build.modules),
        source ? fetchFleetShip(fleet.commanderFid, source.shipId) : fetchStockShip(build.ship),
      ])
      const lines = newModules(sheet.data, start.data, useModuleStorageStore().storage?.modules ?? [])
      const ship = shipToBuy(build)
      const wanted = [
        ...(ship ? [wantedShip(ship, shipTypeLabel(ship))] : []),
        ...modulesToBuy(lines).map(line => wantedModule(line, fittedLabel(line.module))),
      ]
      const labels = (items: WantedItem[]) => items.map(item => item.label)
      const notSearched = lines.filter(line => line.module.preEngineered).map(line => fittedLabel(line.module))
      if (wanted.length === 0) return { project: build.name, toBuy: [], preEngineeredNotSearched: notSearched }

      const { data: found } = await fetchModuleSellers(wanted, from, false)
      const sellers = sellerLines(found.stations, wanted, useVisitsStore().hasVisited)
      return {
        project: build.name,
        from: from.name,
        toBuy: labels(wanted),
        stations: sellers.map(({ seller, permitRequired, sells, lacks }) => ({
          station: seller.station, system: seller.system, distanceLy: Math.round(seller.distance), distanceToArrivalLs: Math.round(seller.distanceToArrival),
          largestPad: seller.pad, permitRequired, stockReadAt: seller.readAt, sells: labels(sells), lacks: labels(lacks),
        })),
        noStationFound: labels(unsoldItems(sellers, wanted)),
        maybeOnlyPreEngineered: labels(wanted.filter(item => found.ambiguous.includes(item.symbol))),
        preEngineeredNotSearched: notSearched,
      }
    },
  },
  {
    name: 'elite_slot_modules',
    title: "Modules d'un emplacement",
    description: "Modules qui vont dans un emplacement d'un vaisseau, avec prix (CR), masse (t) et énergie (MW), et améliorations d'ingénieur possibles. Les dégâts et boucliers se lisent sur la fiche du vaisseau, une fois le projet enregistré.",
    readOnly: true,
    inputSchema: {
      type: 'object',
      properties: {
        ship: ANY_SHIP,
        slot: SLOT,
        search: { type: 'string', minLength: 1, description: 'Mots du nom, de la taille ou de la monture (ex. shield generator, 6A, Gimballed). À donner si la liste est coupée.' },
      },
      required: ['ship', 'slot'],
      additionalProperties: false,
    },
    run: async (args: { ship: string; slot: string; search?: string }) => {
      const { sheet } = await findSheet(await readShips(), args.ship)
      const [choices, recipes] = await Promise.all([fetchSlotModules(sheet.ship, args.slot), fetchShipBlueprints()])
      const matching = args.search ? matchByName(choices.data, args.search, module => [fittedLabel(module), module.nameFr ?? '']) : choices.data
      const listed = matching.slice(0, LISTED_MODULES)
      const targets = [...new Set(listed.flatMap(module => module.target ?? []))]
      const names = (target: string, experimental: boolean) =>
        recipes.data.filter(recipe => recipe.target === target && recipe.experimental === experimental).map(recipe => recipe.name)
      return {
        ship: shipTypeLabel(sheet.ship),
        slot: args.slot,
        total: matching.length,
        modules: listed.map(module => ({ name: fittedLabel(module), price: module.price, mass: module.mass, power: module.power })),
        // Liste coupée : les noms restants, pour préciser la recherche.
        otherNames: matching.length > listed.length ? [...new Set(matching.slice(LISTED_MODULES).map(module => module.name))] : undefined,
        engineering: targets.map(target => ({ module: target, blueprints: names(target, false), experimentals: names(target, true) })),
      }
    },
  },
  {
    name: 'elite_save_ship_build',
    title: 'Enregistrer un projet',
    description: 'Crée un projet de vaisseau à partir d\'un vaisseau existant, ou modifie un projet, emplacement par emplacement. Les améliorations à faire vont dans la wishlist. Modules possibles : elite_slot_modules. Pour montrer le projet : tools_show_page, page elite_ships. Ne change rien dans le jeu.',
    readOnly: false,
    inputSchema: {
      type: 'object',
      properties: {
        name: { type: 'string', minLength: 1, maxLength: 100, description: "Nom du projet. S'il existe déjà, il est modifié ; sinon il est créé." },
        basedOn: { ...ANY_SHIP, description: "Point de départ d'un nouveau projet : vaisseau possédé, autre projet ou vaisseau du jeu. Obligatoire à la création, interdit ensuite." },
        changes: {
          type: 'array',
          description: 'Emplacements à changer ; les autres restent tels quels.',
          items: {
            type: 'object',
            properties: {
              slot: SLOT,
              module: { type: 'string', description: 'Nouveau module (ex. 5A Frame Shift Drive). Absent : le module en place reste.' },
              empty: { type: 'boolean', description: "Vider l'emplacement." },
              blueprint: { type: 'string', description: "Plan d'ingénieur voulu (ex. Increased range)." },
              grade: { type: 'integer', minimum: 1, maximum: 5, description: 'Grade voulu, 5 par défaut avec un plan.' },
              experimental: { type: 'string', description: 'Effet expérimental voulu.' },
            },
            required: ['slot'],
            additionalProperties: false,
          },
        },
      },
      required: ['name'],
      additionalProperties: false,
    },
    run: async (args: { name: string; basedOn?: string; changes?: SlotChange[] }) => {
      const name = args.name.trim()
      if (!name) throw new Error('Donne un nom au projet.')
      const ships = await readShips()
      const existing = ships.builds.find(build => build.name.toLowerCase() === name.toLowerCase())
      if (existing && args.basedOn) throw new Error(`Le projet « ${existing.name} » existe déjà : choisis un autre nom, ou retire basedOn pour le modifier.`)
      if (!existing && !args.basedOn) throw new Error(`Aucun projet « ${name} » : indique basedOn pour le créer.`)

      const base = existing ? null : await findSheet(ships, args.basedOn ?? '')
      const ship = existing?.ship ?? base?.sheet.ship ?? ''
      let modules = existing?.modules ?? (base ? modulesOf(base.sheet) : [])
      for (const change of args.changes ?? []) modules = await applyChange(change, ship, modules)

      const store = useShipBuildsStore()
      const saved = existing
        ? await store.update(existing.id, existing.name, modules)
        : await store.add({ commanderFid: ships.fleet.commanderFid, name, ship, sourceShipId: base?.shipId ?? null, modules })
      const { data: sheet } = await evaluateBuild(saved.ship, saved.modules)
      return { done: existing ? 'Projet modifié' : 'Projet créé', ...sheetView({ label: saved.name, sheet, shipId: saved.sourceShipId }), slots: slotsView(sheet) }
    },
  },
]
