<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { storeToRefs } from 'pinia'
import { useRoute, useRouter } from 'vue-router'
import toast from '@/services/toast'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { RoleCode } from '@/modules/Auth/types/auth.types'
import { useCommanderStore } from '@/modules/EliteDangerous/commander/store/commander.store'
import { useCommanderSyncStore } from '@/modules/EliteDangerous/commander/store/commanderSync.store'
import { useFleetStore } from '@/modules/EliteDangerous/ship/store/fleet.store'
import type { FleetModule, FleetShip } from '@/modules/EliteDangerous/ship/types/ship.types'
import { shipTypeLabel } from '@/modules/EliteDangerous/ship/utils/shipNames'
import { useFrenchNamesStore } from '@/modules/EliteDangerous/frenchNames/store/frenchNames.store'
import EngineersBlock from './components/EngineersBlock.vue'
import CompareBlock from './components/CompareBlock.vue'
import CraftsBlock from './components/CraftsBlock.vue'
import BlueprintDialog from './components/BlueprintDialog.vue'
import BuildEditor from './components/BuildEditor.vue'
import ShipButton from './components/ShipButton.vue'
import ShoppingBlock from './components/ShoppingBlock.vue'
import ShipModulesBlock from './components/ShipModulesBlock.vue'
import StatisticsBlock from './components/StatisticsBlock.vue'
import WishlistBlock from './components/WishlistBlock.vue'
import { fetchFleetShip } from './fetch/outfitting.fetch'
import { useEngineeringPlanStore } from './store/engineeringPlan.store'
import { useEngineeringViewStore } from './store/engineeringView.store'
import { useShipBuildsStore } from './store/shipBuilds.store'
import { useShipComparisonStore, type ComparedShip } from './store/shipComparison.store'
import type { WishlistLine } from './types/engineering.types'
import type { BuildSheet, ShipBuild } from './types/outfitting.types'
import { modulesOf, sourceShipOf } from './utils/shipBuild'
import { formatNumber } from './utils/shipStatistics'
import { moduleOfLine } from './utils/wishlistDraft'
import { errorMessage } from '@/services/errorMessage'

const store = useEngineeringPlanStore()
const commander = useCommanderStore()
const commanderSync = useCommanderSyncStore()
const fleetStore = useFleetStore()
const canEdit = computed(() => useAuthStore().hasModuleAccess('elite_dangerous', RoleCode.USER))
const loading = ref(true)
const selectedShipId = ref<number | null>(null)
const selectedModule = ref<FleetModule | null>(null)
const editedLine = ref<WishlistLine | null>(null)
const { view, shipSource: source } = storeToRefs(useEngineeringViewStore())

// Liste de vaisseaux montrée à gauche, et ce qui y est choisi.
const shipBuilds = useShipBuildsStore()
const selectedBuildId = ref<number | null>(null)
const selectedOffer = ref<string | null>(null)
const offerSearch = ref('')
const ownedSheet = ref<BuildSheet | null>(null)
const sheetLoading = ref(false)
const copying = ref(false)

const selectedBuild = computed(() => shipBuilds.builds.find(build => build.id === selectedBuildId.value) ?? null)
const offers = computed(() => shipBuilds.offers
  .map(offer => ({ ...offer, label: shipTypeLabel(offer.symbol) }))
  .filter(offer => offer.label.toLowerCase().includes(offerSearch.value.trim().toLowerCase()))
  .sort((a, b) => a.label.localeCompare(b.label, 'fr')))

// Vaisseaux à l'équipement connu d'abord, puis par type.
const ships = computed(() => [...fleetStore.ships].sort((a, b) =>
  Number(b.modules !== null) - Number(a.modules !== null) || shipTypeLabel(a.type).localeCompare(shipTypeLabel(b.type), 'fr')))
const ship = computed(() => ships.value.find(candidate => candidate.shipId === selectedShipId.value) ?? null)
const wishlist = computed(() => store.wishlist.filter(line => line.commanderFid === commander.shownFid))
const craftWishes = computed(() => store.craftWishes.filter(wish => wish.commanderFid === commander.shownFid))
const shipWishlist = computed(() => wishlist.value.filter(line => line.shipId === selectedShipId.value))

function editLine(line: WishlistLine) {
  editedLine.value = line
  selectedModule.value = moduleOfLine(line, ships.value)
}

function closeDialog() {
  selectedModule.value = null
  editedLine.value = null
}

// Fiche du vaisseau possédé ; absente si ses données ne sont pas encore publiées, le reste de la page marche sans elle.
watch(() => ship.value && `${commander.shownFid}-${ship.value.shipId}-${ship.value.at}`, async () => {
  const current = ship.value
  ownedSheet.value = null
  sheetLoading.value = false
  if (!current?.modules || !commander.shownFid) return
  sheetLoading.value = true
  try {
    const { data } = await fetchFleetShip(commander.shownFid, current.shipId)
    if (ship.value?.shipId === current.shipId) ownedSheet.value = data
  } catch (e) {
    console.warn('[EliteEngineering] Fiche du vaisseau indisponible', e)
  } finally {
    if (ship.value?.shipId === current.shipId) sheetLoading.value = false
  }
})

// ?build=<id>, ?ship=<id> ou ?view=<vue> : ce qu'un assistant IA demande de montrer, page déjà ouverte ou non.
const route = useRoute()
const router = useRouter()

async function openRequested() {
  const { build, ship: shipId, view: requestedView } = route.query
  if (!build && !shipId && !requestedView) return
  await router.replace({ query: {} })
  if (requestedView === 'shopping' || requestedView === 'engineers' || requestedView === 'crafts') {
    view.value = requestedView
    return
  }
  view.value = 'ships'
  if (build) {
    source.value = 'builds'
    selectedBuildId.value = Number(build)
  }
  if (shipId) {
    source.value = 'fleet'
    selectedShipId.value = Number(shipId)
  }
}

watch(() => route.query, openRequested)

function openBuild(build: ShipBuild) {
  source.value = 'builds'
  selectedBuildId.value = build.id
}

// Vaisseau ou projet ouvert, à envoyer dans « Comparer » ; un projet y va tel qu'il est enregistré.
const comparable = computed<ComparedShip | null>(() => {
  if (source.value === 'fleet' && ownedSheet.value && ship.value) return { kind: 'fleet', id: String(ship.value.shipId) }
  if (source.value === 'builds' && selectedBuild.value) return { kind: 'builds', id: String(selectedBuild.value.id) }
  if (source.value === 'game' && selectedOffer.value) return { kind: 'game', id: selectedOffer.value }
  return null
})
const comparison = useShipComparisonStore()

function compareShip() {
  if (!comparable.value) return
  comparison.add(comparable.value)
  source.value = 'compare'
}

async function copyShip() {
  if (!ownedSheet.value || !commander.shownFid || !ship.value) return
  copying.value = true
  try {
    openBuild(await shipBuilds.add({
      commanderFid: commander.shownFid,
      name: `${shipTypeLabel(ownedSheet.value.ship)}, copie`,
      ship: ownedSheet.value.ship,
      sourceShipId: ship.value.shipId,
      modules: modulesOf(ownedSheet.value),
    }))
    toast.success('Copié en projet')
  } catch (error) {
    toast.error(errorMessage(error, 'Erreur lors de la copie du vaisseau'))
  } finally {
    copying.value = false
  }
}

function equipmentDetail(candidate: FleetShip): string {
  if (!candidate.modules) return 'équipement inconnu'
  const count = candidate.modules.filter(module => module.engineering).length
  return `${count} amélioré${count > 1 ? 's' : ''}`
}

// Noms français appris en jeu : relus une fois la fenêtre fermée, pour ne pas toucher à un choix en cours.
const frenchNames = useFrenchNamesStore()
let shownNames = frenchNames.learned
watch([() => frenchNames.learned, selectedModule], async () => {
  if (selectedModule.value || shownNames === frenchNames.learned) return
  shownNames = frenchNames.learned
  try {
    await loadAll()
  } catch (e) {
    console.warn('[EliteEngineering] Noms français relus à la prochaine ouverture', e)
  }
})

const loadAll = () => Promise.all([store.load(), commanderSync.loadProfiles()])

// Aucun vaisseau choisi, vendu, ou autre commandant : le dernier dont l'équipement a été lu.
watch(ships, (owned) => {
  if (owned.some(candidate => candidate.shipId === selectedShipId.value)) return
  const latest = owned.filter(candidate => candidate.modules).sort((a, b) => b.at.localeCompare(a.at))[0]
  selectedShipId.value = latest?.shipId ?? owned[0]?.shipId ?? null
}, { immediate: true })

onMounted(async () => {
  try {
    // Sans les projets ni les vaisseaux du jeu, le reste de la page marche.
    void shipBuilds.load().catch(() => toast.error('Erreur lors du chargement des projets'))
    await loadAll()
    await openRequested()
  } catch {
    toast.error('Erreur lors du chargement de l\'ingénierie')
  } finally {
    loading.value = false
  }
})
</script>

<template>
  <div class="engineering-page">
    <template v-if="fleetStore.fleet">
      <div class="views" role="tablist" aria-label="Vue">
        <button type="button" role="tab" :aria-selected="view === 'ships'" :class="{ active: view === 'ships' }" @click="view = 'ships'">
          <i class="mdi mdi-rocket-launch" aria-hidden="true" /> Vaisseaux
        </button>
        <button type="button" role="tab" :aria-selected="view === 'crafts'" :class="{ active: view === 'crafts' }" @click="view = 'crafts'">
          <i class="mdi mdi-flask-outline" aria-hidden="true" /> Autres recettes
        </button>
        <button type="button" role="tab" :aria-selected="view === 'shopping'" :class="{ active: view === 'shopping' }" @click="view = 'shopping'">
          <i class="mdi mdi-cart-outline" aria-hidden="true" /> Liste de courses
        </button>
        <button type="button" role="tab" :aria-selected="view === 'engineers'" :class="{ active: view === 'engineers' }" @click="view = 'engineers'">
          <i class="mdi mdi-account-wrench-outline" aria-hidden="true" /> Ingénieurs
        </button>
      </div>

      <ShoppingBlock v-if="view === 'shopping'" :lines="wishlist" :crafts="craftWishes" :can-edit="canEdit" @edit="editLine" />

      <!-- Gardée en mémoire : un équipement en cours survit au changement de vue. -->
      <div v-show="view === 'ships'" class="ships-view" :class="{ 'with-wishlist': source === 'fleet' }">
        <div class="options sources">
          <button type="button" class="option" :class="{ active: source === 'fleet' }" @click="source = 'fleet'">Mes vaisseaux</button>
          <button type="button" class="option" :class="{ active: source === 'builds' }" @click="source = 'builds'">Mes projets</button>
          <button type="button" class="option" :class="{ active: source === 'game' }" @click="source = 'game'">Tous les vaisseaux</button>
          <button type="button" class="option" :class="{ active: source === 'compare' }" @click="source = 'compare'">Comparer</button>
          <span class="spacer" />
          <button v-if="comparable" type="button" class="option" title="L'ajouter à la comparaison" @click="compareShip">
            <i class="mdi mdi-compare-horizontal" aria-hidden="true" /> Comparer ce vaisseau
          </button>
          <button v-if="source === 'fleet' && canEdit && ownedSheet" type="button" class="option" :disabled="copying" @click="copyShip">
            <i class="mdi mdi-content-copy" aria-hidden="true" /> Copier en projet
          </button>
        </div>

        <CompareBlock v-if="source === 'compare'" />

        <nav v-if="source === 'builds'" class="card ship-list" aria-label="Mes projets">
          <ShipButton
            v-for="build in shipBuilds.builds"
            :key="build.id"
            :label="build.name"
            :detail="shipTypeLabel(build.ship)"
            :active="build.id === selectedBuildId"
            :copied="build.sourceShipId !== null"
            @click="selectedBuildId = build.id"
          />
          <small v-if="shipBuilds.builds.length === 0" class="hint">Aucun projet.</small>
        </nav>

        <nav v-if="source === 'game'" class="card ship-list" aria-label="Tous les vaisseaux">
          <input v-model="offerSearch" type="search" placeholder="Chercher" aria-label="Chercher un vaisseau">
          <ShipButton
            v-for="offer in offers"
            :key="offer.symbol"
            :label="offer.label"
            :detail="offer.price === null ? 'caractéristiques pas encore publiées' : `${formatNumber(offer.price)} CR`"
            :active="offer.symbol === selectedOffer"
            :disabled="!offer.known"
            @click="selectedOffer = offer.symbol"
          />
          <small v-if="shipBuilds.offers.length === 0" class="hint">Données des vaisseaux pas encore publiées.</small>
        </nav>

        <!-- Un équipement modifié mais pas enregistré reste tel quel en passant d'un vaisseau à l'autre. -->
        <KeepAlive>
          <BuildEditor
            v-if="source === 'builds' && selectedBuild"
            :key="`build-${selectedBuild.id}`"
            :ship="selectedBuild.ship"
            :build="selectedBuild"
            :source="sourceShipOf(selectedBuild, ships)"
            :commander-fid="fleetStore.fleet.commanderFid"
            :can-edit="canEdit"
            @removed="selectedBuildId = null"
          />
          <BuildEditor
            v-else-if="source === 'game' && selectedOffer"
            :key="`game-${selectedOffer}`"
            :ship="selectedOffer"
            :build="null"
            :source="null"
            :commander-fid="fleetStore.fleet.commanderFid"
            :can-edit="canEdit"
            @created="openBuild"
          />
        </KeepAlive>
        <section v-if="(source === 'builds' && !selectedBuild) || (source === 'game' && !selectedOffer)" class="card empty">
          <strong>{{ source === 'builds' ? 'Choisis un projet' : 'Choisis un vaisseau' }}</strong>
          <small v-if="source === 'builds'">Pour en créer un, pars d'un vaisseau du jeu ou copie un des tiens.</small>
          <small v-else>Il s'ouvre avec son équipement d'origine ; clique sur un emplacement pour le changer.</small>
        </section>

        <nav v-if="source === 'fleet'" class="card ship-list" aria-label="Vaisseaux">
          <ShipButton
            v-for="candidate in ships"
            :key="candidate.shipId"
            :label="shipTypeLabel(candidate.type)"
            :detail="equipmentDetail(candidate)"
            :active="candidate.shipId === selectedShipId"
            @click="selectedShipId = candidate.shipId"
          />
        </nav>
        <StatisticsBlock v-if="source === 'fleet' && (ownedSheet || sheetLoading)" class="summary" :statistics="ownedSheet?.statistics ?? null" />
        <ShipModulesBlock v-if="source === 'fleet' && ship" :ship="ship" :slots="ownedSheet?.slots ?? []" :wishlist="shipWishlist" :can-edit="canEdit" @select="selectedModule = $event" />
        <WishlistBlock v-if="source === 'fleet'" :lines="wishlist" :crafts="craftWishes" :can-edit="canEdit" @edit="editLine" />
      </div>

      <EngineersBlock v-if="view === 'engineers'" :lines="wishlist" :crafts="craftWishes" />

      <div v-if="view === 'crafts'" class="crafts-view">
        <CraftsBlock :commander-fid="fleetStore.fleet.commanderFid" :can-edit="canEdit" />
        <WishlistBlock :lines="wishlist" :crafts="craftWishes" :can-edit="canEdit" @edit="editLine" />
      </div>

      <BlueprintDialog
        v-if="selectedModule"
        :module="selectedModule"
        :ship-id="selectedShipId"
        :commander-fid="fleetStore.fleet.commanderFid"
        :line="editedLine"
        @close="closeDialog"
      />
    </template>

    <section v-else class="card empty" :aria-busy="loading">
      <template v-if="!loading">
        <strong>Aucun vaisseau connu</strong>
        <small>Lance le jeu avec Tools (application de bureau) ouvert : il lit ton équipement dans le journal.</small>
      </template>
    </section>
  </div>
</template>

<style lang="scss" scoped>
@use './components/engineering.scss';

.engineering-page {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;

  // Cadre et titre communs aux blocs de la page, comme la page Fleet carrier.
  :deep(.card) {
    min-width: 0;
    margin: 0;
    padding: 0.8rem 1rem;
    background: var(--pico-card-background-color);
    border: 1px solid var(--pico-card-border-color);
    border-radius: var(--pico-border-radius);

    h4 {
      display: flex;
      align-items: baseline;
      gap: 0.5rem;
      margin: 0 0 0.4rem;
      font-size: 0.85rem;
      font-weight: 600;

      .mdi { color: var(--pico-primary); }
      small { color: var(--pico-muted-color); font-size: 0.75rem; font-weight: 400; }
    }
  }

  :deep(.muted) { color: var(--pico-muted-color); font-size: 0.8rem; }

  :deep(.empty) {
    display: flex;
    flex-direction: column;
    gap: 0.2rem;
    padding: 1.5rem;
    color: var(--pico-muted-color);
    font-size: 0.85rem;
    text-align: center;
  }
}

.crafts-view {
  display: grid;
  grid-template-columns: minmax(0, 1fr) 18.5rem;
  align-items: start;
  gap: 0.75rem;

  @media (max-width: 1000px) { grid-template-columns: minmax(0, 1fr); }
}

.views {
  display: flex;
  gap: 1.25rem;
  border-bottom: 1px solid var(--pico-muted-border-color);

  button {
    width: auto;
    margin: 0 0 -1px;
    padding: 0.35rem 0;
    color: var(--pico-muted-color);
    font-size: 0.9rem;
    font-weight: 400;
    background: none;
    border: none;
    border-bottom: 2px solid transparent;
    border-radius: 0;
    box-shadow: none;

    &:hover { color: var(--pico-color); }
    &.active { color: var(--pico-color); border-bottom-color: var(--pico-primary); }
    &.active .mdi { color: var(--pico-primary); }
  }
}

.ships-view {
  display: grid;
  grid-template-columns: 12rem minmax(0, 1fr);
  align-items: start;
  gap: 0.75rem;

  &.with-wishlist { grid-template-columns: 12rem minmax(0, 1fr) 18.5rem; }

  // Statistiques sur toute la largeur, au-dessus de la liste et des modules.
  @media (min-width: 761px) { :deep(.summary) { grid-row: 2; grid-column: 1 / -1; } }
  @media (max-width: 1100px) { &, &.with-wishlist { grid-template-columns: 11rem minmax(0, 1fr); } }
  @media (max-width: 760px) {
    &, &.with-wishlist { grid-template-columns: minmax(0, 1fr); }
    :deep(.summary) { order: 1; }
  }
}

.sources { grid-column: 1 / -1; }
.spacer { flex: 1; }
.hint { display: block; padding: 0.35rem 0.6rem; color: var(--pico-muted-color); font-size: 0.75rem; }

.engineering-page .ship-list {
  max-height: 75vh;
  padding: 0.35rem;
  overflow-y: auto;

  input { height: 1.9rem; margin: 0 0 0.35rem; padding-block: 0.2rem; font-size: 0.8rem; }
}
</style>
