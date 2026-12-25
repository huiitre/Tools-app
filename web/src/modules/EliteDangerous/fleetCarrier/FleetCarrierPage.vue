<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import toast from '@/services/toast'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import CarrierBalanceBlock from './components/CarrierBalanceBlock.vue'
import CarrierHoldBlock from './components/CarrierHoldBlock.vue'
import CarrierJumpStatus from './components/CarrierJumpStatus.vue'
import CarrierNextSystem from './components/CarrierNextSystem.vue'
import CarrierRangeSummary from './components/CarrierRangeSummary.vue'
import CarrierRouteBlock from './components/CarrierRouteBlock.vue'
import CarrierShipsBlock from './components/CarrierShipsBlock.vue'
import CarrierUpkeepBlock from './components/CarrierUpkeepBlock.vue'
import TritiumWarning from './components/TritiumWarning.vue'
import { useFleetCarrierStore } from './store/fleetCarrier.store'
import { distanceToCarrier, formatLy, nextCarrierStep } from './utils/carrierRoute'

const store = useFleetCarrierStore()
const navigation = useNavigationStore()
const loading = ref(true)

const carrier = computed(() => store.carrier)
const next = computed(() => nextCarrierStep(carrier.value?.route ?? null))
const distance = computed(() => distanceToCarrier(carrier.value?.position ?? null, navigation.currentSystem))

onMounted(async () => {
  try {
    await store.load()
  } catch {
    toast.error('Erreur lors du chargement du fleet carrier')
  } finally {
    loading.value = false
  }
})
</script>

<template>
  <div class="fleet-carrier-page">
    <template v-if="carrier">
      <section class="card hero">
        <i class="mdi mdi-ferry hero-icon" aria-hidden="true" />
        <div class="identity">
          <h2>{{ carrier.name ?? 'Fleet carrier' }} <small v-if="carrier.callsign">{{ carrier.callsign }}</small></h2>
          <span class="place">
            <strong v-if="carrier.position">{{ carrier.position.systemName }}</strong>
            <template v-else>Position inconnue</template>
            <template v-if="distance !== null"> · {{ distance < 0.1 ? 'dans ton système' : `à ${formatLy(distance)} de toi` }}</template>
          </span>
        </div>
        <CarrierRangeSummary v-if="carrier.range" :range="carrier.range" />
        <CarrierNextSystem :route="carrier.route" />
        <CarrierJumpStatus class="jump" :jump="carrier.jump" :position="carrier.position" />
      </section>

      <p v-if="carrier.status?.pendingDecommission" class="card alert" role="alert">
        <i class="mdi mdi-alert" aria-hidden="true" /> Mise hors service demandée pour ce carrier.
      </p>
      <TritiumWarning class="card" :next="next" :fuel="carrier.fuel" />

      <CarrierBalanceBlock :finance="carrier.finance" :projection="carrier.balance" />
      <div class="columns">
        <CarrierUpkeepBlock :services="carrier.services" :weekly-upkeep="carrier.balance?.weeklyUpkeep ?? null" />
        <CarrierHoldBlock :fuel="carrier.fuel" :status="carrier.status" :position="carrier.position" />
        <CarrierShipsBlock :ships="carrier.ships" />
      </div>
      <CarrierRouteBlock :carrier="carrier" />
    </template>

    <section v-else class="card empty" :aria-busy="loading">
      <template v-if="!loading">
        <i class="mdi mdi-ferry" aria-hidden="true" />
        <strong>Aucun fleet carrier connu</strong>
        <small>Ouvre la gestion du carrier en jeu, avec Tools (application de bureau) lancé.</small>
      </template>
    </section>
  </div>
</template>

<style lang="scss" scoped>
.fleet-carrier-page {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
  width: 100%;
  max-width: 1300px;
  margin: 0 auto;
  padding: 1rem 1.5rem;

  // Cadre et titre communs aux blocs de la page.
  :deep(.card) {
    margin: 0;
    padding: 1rem 1.1rem;
    background: var(--pico-card-background-color);
    border: 1px solid var(--pico-card-border-color);
    border-radius: var(--pico-border-radius);

    h4 {
      margin: 0 0 0.75rem;
      font-size: 1rem;
      font-weight: 700;

      .mdi { margin-right: 0.35rem; color: var(--pico-primary); }
    }

    strong { font-weight: 700; }
  }

  :deep(.muted) { color: var(--pico-muted-color); font-size: 0.8rem; }

  // Liste « libellé … valeur ».
  :deep(.rows) {
    margin: 0;
    padding: 0;
    font-size: 0.85rem;

    li {
      display: flex;
      justify-content: space-between;
      gap: 1rem;
      margin: 0;
      padding: 0.25rem 0;
      list-style: none;
      border-bottom: 1px solid var(--pico-muted-border-color);
      font-variant-numeric: tabular-nums;

      &:last-child { border-bottom: none; }

      > span:first-child { color: var(--pico-muted-color); }
    }
  }
}

.hero {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 1rem 1.75rem;
}

.hero-icon { color: var(--pico-primary); font-size: 2.2rem; line-height: 1; }

.identity {
  display: flex;
  flex-direction: column;
  gap: 0.35rem;
  min-width: 0;

  h2 { margin: 0; font-size: 1.4rem; font-weight: 700; }
  small { color: var(--pico-muted-color); font-size: 0.8rem; font-weight: 400; }
}

.place { font-size: 0.9rem; }
.jump { margin-left: auto; }
.alert { color: #e5484d; font-weight: 600; }

.columns {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(17rem, 1fr));
  gap: 0.75rem;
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
