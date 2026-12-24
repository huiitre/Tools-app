<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import toast from '@/services/toast'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { RoleCode } from '@/modules/Auth/types/auth.types'
import { shipTypeLabel } from '@/modules/EliteDangerous/ship/utils/shipNames'
import { useFrenchNamesStore } from '@/modules/EliteDangerous/frenchNames/store/frenchNames.store'
import EngineersBlock from './components/EngineersBlock.vue'
import CraftsBlock from './components/CraftsBlock.vue'
import BlueprintDialog from './components/BlueprintDialog.vue'
import ShoppingBlock from './components/ShoppingBlock.vue'
import ShipModulesBlock from './components/ShipModulesBlock.vue'
import WishlistBlock from './components/WishlistBlock.vue'
import { useEngineeringPlanStore } from './store/engineeringPlan.store'
import type { FleetModule, FleetShip, WishlistLine } from './types/engineering.types'
import { moduleOfLine } from './utils/wishlistDraft'

const store = useEngineeringPlanStore()
const canEdit = computed(() => useAuthStore().hasModuleAccess('elite_dangerous', RoleCode.USER))
const loading = ref(true)
const selectedShipId = ref<number | null>(null)
const selectedModule = ref<FleetModule | null>(null)
const editedLine = ref<WishlistLine | null>(null)
const view = ref<'ships' | 'crafts' | 'shopping' | 'engineers'>('ships')

const fleet = computed(() => store.fleet)
// Vaisseaux à l'équipement connu d'abord, puis par type.
const ships = computed(() => [...(fleet.value?.ships ?? [])].sort((a, b) =>
  Number(b.modules !== null) - Number(a.modules !== null) || shipTypeLabel(a.type).localeCompare(shipTypeLabel(b.type), 'fr')))
const ship = computed(() => ships.value.find(candidate => candidate.shipId === selectedShipId.value) ?? null)
const wishlist = computed(() => store.wishlist.filter(line => line.commanderFid === fleet.value?.commanderFid))
const craftWishes = computed(() => store.craftWishes.filter(wish => wish.commanderFid === fleet.value?.commanderFid))
const shipWishlist = computed(() => wishlist.value.filter(line => line.shipId === selectedShipId.value))

function editLine(line: WishlistLine) {
  editedLine.value = line
  selectedModule.value = moduleOfLine(line, ships.value)
}

function closeDialog() {
  selectedModule.value = null
  editedLine.value = null
}

const engineeredCount = (candidate: FleetShip) => (candidate.modules ?? []).filter(module => module.engineering).length

// Noms français appris en jeu : relus une fois la fenêtre fermée, pour ne pas toucher à un choix en cours.
const frenchNames = useFrenchNamesStore()
let shownNames = frenchNames.learned
watch([() => frenchNames.learned, selectedModule], async () => {
  if (selectedModule.value || shownNames === frenchNames.learned) return
  shownNames = frenchNames.learned
  try {
    await store.load()
  } catch (e) {
    console.warn('[EliteEngineering] Noms français relus à la prochaine ouverture', e)
  }
})

onMounted(async () => {
  try {
    await store.load()
    // Par défaut, le dernier vaisseau dont l'équipement a été lu.
    const latest = [...ships.value].filter(candidate => candidate.modules).sort((a, b) => b.at.localeCompare(a.at))[0]
    selectedShipId.value = latest?.shipId ?? ships.value[0]?.shipId ?? null
  } catch {
    toast.error('Erreur lors du chargement de l\'ingénierie')
  } finally {
    loading.value = false
  }
})
</script>

<template>
  <div class="engineering-page">
    <template v-if="fleet">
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

      <ShoppingBlock v-if="view === 'shopping'" :lines="wishlist" :crafts="craftWishes" :fleet="fleet" :can-edit="canEdit" @edit="editLine" />

      <div v-if="view === 'ships'" class="ships-view">
        <nav class="card ship-list" aria-label="Vaisseaux">
          <button
            v-for="candidate in ships"
            :key="candidate.shipId"
            type="button"
            class="ship"
            :class="{ active: candidate.shipId === selectedShipId }"
            :aria-current="candidate.shipId === selectedShipId"
            @click="selectedShipId = candidate.shipId"
          >
            {{ shipTypeLabel(candidate.type) }}
            <small v-if="candidate.modules">{{ engineeredCount(candidate) }} amélioré{{ engineeredCount(candidate) > 1 ? 's' : '' }}</small>
            <small v-else>équipement inconnu</small>
          </button>
        </nav>
        <ShipModulesBlock v-if="ship" :ship="ship" :wishlist="shipWishlist" :can-edit="canEdit" @select="selectedModule = $event" />
        <WishlistBlock :lines="wishlist" :crafts="craftWishes" :fleet="fleet" :can-edit="canEdit" @edit="editLine" />
      </div>

      <EngineersBlock v-if="view === 'engineers'" :lines="wishlist" :crafts="craftWishes" :fleet="fleet" />

      <div v-if="view === 'crafts'" class="crafts-view">
        <CraftsBlock :commander-fid="fleet.commanderFid" :engineers="fleet.engineers?.engineers ?? []" :can-edit="canEdit" />
        <WishlistBlock :lines="wishlist" :crafts="craftWishes" :fleet="fleet" :can-edit="canEdit" @edit="editLine" />
      </div>

      <BlueprintDialog
        v-if="selectedModule"
        :module="selectedModule"
        :ship-id="selectedShipId"
        :commander-fid="fleet.commanderFid"
        :engineers="fleet.engineers?.engineers ?? []"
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
.engineering-page {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
  width: 100%;
  max-width: 1300px;
  margin: 0 auto;
  padding: 1rem 1.5rem;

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
  grid-template-columns: 12rem minmax(0, 1fr) 18.5rem;
  align-items: start;
  gap: 0.75rem;

  @media (max-width: 1100px) { grid-template-columns: 11rem minmax(0, 1fr); }
  @media (max-width: 760px) { grid-template-columns: minmax(0, 1fr); }
}

.engineering-page .ship-list { padding: 0.35rem; }

.ship {
  display: flex;
  flex-direction: column;
  width: 100%;
  margin: 0;
  padding: 0.35rem 0.6rem;
  color: var(--pico-color);
  font-size: 0.83rem;
  font-weight: 400;
  line-height: 1.3;
  text-align: left;
  background: none;
  border: none;
  border-radius: var(--pico-border-radius);
  box-shadow: none;

  small { color: var(--pico-muted-color); font-size: 0.72rem; }
  &:hover { background: color-mix(in srgb, var(--pico-muted-color) 14%, transparent); }
  &.active { font-weight: 600; background: color-mix(in srgb, var(--pico-primary) 16%, transparent); }
}
</style>
