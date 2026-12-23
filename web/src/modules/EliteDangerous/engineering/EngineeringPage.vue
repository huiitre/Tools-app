<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import toast from '@/services/toast'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { RoleCode } from '@/modules/Auth/types/auth.types'
import { shipTypeLabel } from '@/modules/EliteDangerous/ship/utils/shipNames'
import BlueprintDialog from './components/BlueprintDialog.vue'
import ShipModulesBlock from './components/ShipModulesBlock.vue'
import WishlistBlock from './components/WishlistBlock.vue'
import { useEngineeringPlanStore } from './store/engineeringPlan.store'
import type { FleetModule, FleetShip } from './types/engineering.types'

const store = useEngineeringPlanStore()
const canEdit = computed(() => useAuthStore().hasModuleAccess('elite_dangerous', RoleCode.USER))
const loading = ref(true)
const selectedShipId = ref<number | null>(null)
const selectedModule = ref<FleetModule | null>(null)

const fleet = computed(() => store.fleet)
// Vaisseaux à l'équipement connu d'abord, puis par type.
const ships = computed(() => [...(fleet.value?.ships ?? [])].sort((a, b) =>
  Number(b.modules !== null) - Number(a.modules !== null) || shipTypeLabel(a.type).localeCompare(shipTypeLabel(b.type), 'fr')))
const ship = computed(() => ships.value.find(candidate => candidate.shipId === selectedShipId.value) ?? null)
const wishlist = computed(() => store.wishlist.filter(line => line.commanderFid === fleet.value?.commanderFid))
const shipWishlist = computed(() => wishlist.value.filter(line => line.shipId === selectedShipId.value))

const engineeredCount = (candidate: FleetShip) => (candidate.modules ?? []).filter(module => module.engineering).length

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
      <section class="card hero">
        <i class="mdi mdi-wrench hero-icon" aria-hidden="true" />
        <div class="identity">
          <h2>Ingénierie</h2>
          <span class="muted">CMDR {{ fleet.commanderName }}</span>
        </div>
        <dl class="stats">
          <div><dt>Vaisseaux</dt><dd>{{ ships.length }}</dd></div>
          <div><dt>Modules améliorés</dt><dd>{{ ships.reduce((sum, candidate) => sum + engineeredCount(candidate), 0) }}</dd></div>
          <div><dt>Wishlist</dt><dd>{{ wishlist.length }}</dd></div>
        </dl>
      </section>

      <div class="ship-list" role="tablist" aria-label="Vaisseaux">
        <button
          v-for="candidate in ships"
          :key="candidate.shipId"
          type="button"
          role="tab"
          class="ship"
          :class="{ active: candidate.shipId === selectedShipId, unknown: !candidate.modules }"
          :aria-selected="candidate.shipId === selectedShipId"
          @click="selectedShipId = candidate.shipId"
        >
          <i class="mdi mdi-rocket-launch" aria-hidden="true" />
          <span class="ship-text">
            <strong>{{ shipTypeLabel(candidate.type) }}</strong>
            <small>
              {{ candidate.ident ?? candidate.name ?? '—' }} ·
              <template v-if="candidate.modules">{{ engineeredCount(candidate) }} amélioré{{ engineeredCount(candidate) > 1 ? 's' : '' }}</template>
              <template v-else>équipement inconnu</template>
            </small>
          </span>
        </button>
      </div>

      <div class="columns">
        <ShipModulesBlock v-if="ship" :ship="ship" :wishlist="shipWishlist" :can-edit="canEdit" @select="selectedModule = $event" />
        <WishlistBlock :lines="wishlist" :fleet="fleet" :can-edit="canEdit" />
      </div>

      <BlueprintDialog
        v-if="selectedModule && ship"
        :module="selectedModule"
        :ship-id="ship.shipId"
        :commander-fid="fleet.commanderFid"
        :engineers="fleet.engineers?.engineers ?? []"
        @close="selectedModule = null"
      />
    </template>

    <section v-else class="card empty" :aria-busy="loading">
      <template v-if="!loading">
        <i class="mdi mdi-wrench" aria-hidden="true" />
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
  max-width: 1400px;
  margin: 0 auto;
  padding: 1rem 1.5rem;

  // Cadre et titre communs aux blocs de la page, comme la page Fleet carrier.
  :deep(.card) {
    margin: 0;
    padding: 1rem 1.1rem;
    background: var(--pico-card-background-color);
    border: 1px solid var(--pico-card-border-color);
    border-radius: calc(var(--pico-border-radius) * 2);

    h4 {
      display: flex;
      align-items: center;
      margin: 0 0 0.75rem;
      font-size: 0.95rem;
      font-weight: 700;

      .mdi { margin-right: 0.4rem; color: var(--pico-primary); }
    }
  }

  :deep(.muted) { color: var(--pico-muted-color); font-size: 0.8rem; }
}

.hero {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 1rem 1.75rem;
  background: linear-gradient(120deg, color-mix(in srgb, var(--pico-primary) 14%, var(--pico-card-background-color)), var(--pico-card-background-color) 55%) !important;
}

.hero-icon { color: var(--pico-primary); font-size: 2.2rem; line-height: 1; }

.identity {
  display: flex;
  flex-direction: column;
  gap: 0.15rem;

  h2 { margin: 0; font-size: 1.4rem; font-weight: 700; }
}

.stats {
  display: flex;
  gap: 0.6rem;
  margin: 0 0 0 auto;

  div {
    min-width: 6.5rem;
    padding: 0.45rem 0.8rem;
    border: 1px solid var(--pico-muted-border-color);
    border-radius: 10px;
    background: color-mix(in srgb, var(--pico-background-color) 40%, transparent);
  }

  dt { color: var(--pico-muted-color); font-size: 0.68rem; font-weight: 600; text-transform: uppercase; }
  dd { margin: 0; font-size: 1.25rem; font-weight: 700; font-variant-numeric: tabular-nums; }
}

.ship-list {
  display: flex;
  gap: 0.5rem;
  padding-bottom: 0.2rem;
  overflow-x: auto;
}

.ship {
  display: flex;
  flex: 0 0 auto;
  align-items: center;
  gap: 0.6rem;
  width: auto;
  margin: 0;
  padding: 0.55rem 0.9rem;
  color: var(--pico-color);
  text-align: left;
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-muted-border-color);
  border-radius: 12px;
  box-shadow: none;
  transition: border-color 0.15s, background 0.15s;

  .mdi { color: var(--pico-muted-color); font-size: 1.2rem; }
  &:hover { border-color: var(--pico-primary); }

  &.active {
    border-color: var(--pico-primary);
    background: color-mix(in srgb, var(--pico-primary) 12%, var(--pico-card-background-color));
    box-shadow: 0 0 0 1px var(--pico-primary);

    .mdi { color: var(--pico-primary); }
  }

  &.unknown { opacity: 0.6; }
}

.ship-text {
  display: flex;
  flex-direction: column;
  line-height: 1.25;

  strong { font-size: 0.85rem; }
  small { color: var(--pico-muted-color); font-size: 0.7rem; white-space: nowrap; }
}

.columns {
  display: grid;
  grid-template-columns: minmax(0, 1fr) 20rem;
  gap: 0.75rem;
  align-items: start;

  @media (max-width: 1000px) { grid-template-columns: 1fr; }
}

.empty {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 0.2rem;
  color: var(--pico-muted-color);
  text-align: center;

  .mdi { font-size: 1.8rem; }
  strong { color: var(--pico-color); font-size: 0.9rem; }
}
</style>
