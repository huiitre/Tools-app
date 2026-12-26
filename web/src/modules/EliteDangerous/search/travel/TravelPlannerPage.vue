<script setup lang="ts">
import { computed, ref } from 'vue'
import { useRouter } from 'vue-router'
import toast from '@/services/toast'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { RoleCode } from '@/modules/Auth/types/auth.types'
import { formatLy } from '@/modules/EliteDangerous/fleetCarrier/utils/carrierRoute'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { useShipStore } from '@/modules/EliteDangerous/ship/store/ship.store'
import SystemNameField from '../components/SystemNameField.vue'
import { useTravelPlannerStore } from './travelPlanner.store'

// Sous-onglet « Trajet » de la page Recherche : d'un système à un autre avec le vaisseau piloté.
const planner = useTravelPlannerStore()
const navigation = useNavigationStore()
const ship = useShipStore()
const router = useRouter()
const canPlan = computed(() => useAuthStore().hasModuleAccess('elite_dangerous', RoleCode.USER))
const creating = ref(false)

const shipLabel = computed(() => ship.info ? [ship.info.type, ship.info.name, ship.info.ident].filter(Boolean).join(' · ') : null)
const messageOf = (error: unknown, fallback: string) => error instanceof Error && error.message ? error.message : fallback

async function plan() {
  try {
    await planner.plan()
  } catch (error) {
    toast.error(messageOf(error, 'Erreur lors du calcul du trajet'))
  }
}

async function create() {
  creating.value = true
  try {
    const { id } = await planner.createItinerary()
    toast.success('Itinéraire créé')
    await router.push({ name: 'elite_dangerous_itinerary', query: { open: id } })
  } catch (error) {
    toast.error(messageOf(error, "Erreur lors de la création de l'itinéraire"))
  } finally {
    creating.value = false
  }
}
</script>

<template>
  <div class="page">
    <form class="card" @submit.prevent="plan">
      <div class="systems">
        <label>
          Départ
          <SystemNameField v-model="planner.origin" :placeholder="navigation.currentSystem?.name ?? 'Nom du système'" />
          <small v-if="navigation.currentSystem">Vide : ta position</small>
        </label>
        <label>Arrivée <SystemNameField v-model="planner.arrival" placeholder="Nom du système" /></label>
      </div>

      <div class="options">
        <label><input v-model="planner.useNeutrons" type="checkbox"> Utiliser les étoiles à neutrons</label>
        <label><input v-model="planner.refuelEverywhere" type="checkbox"> Plein à chaque étoile écopable</label>
      </div>

      <p class="muted">
        <template v-if="shipLabel">Vaisseau piloté : {{ shipLabel }}<template v-if="ship.cargoTonnes"> · {{ ship.cargoTonnes }} t en soute</template> · départ réservoir plein</template>
        <template v-else>Vaisseau inconnu : lance Tools (application de bureau) avec le journal du jeu.</template>
      </p>

      <div class="actions">
        <button v-if="canPlan" type="submit" :aria-busy="planner.planning" :disabled="planner.planning || !shipLabel">
          {{ planner.planning ? 'Calcul en cours' : 'Calculer' }}
        </button>
        <small v-if="planner.planning" class="muted">Une minute ou plus selon la distance. Tu peux changer de page.</small>
      </div>
    </form>

    <section v-if="planner.planned" class="card">
      <h5>{{ planner.planned.source }} → {{ planner.planned.destination }}</h5>
      <ul class="totals">
        <li><span>Sauts</span><strong>{{ planner.planned.jumps }}</strong></li>
        <li><span>Étoiles à neutrons</span><strong>{{ planner.planned.neutrons }}</strong></li>
        <li><span>Pleins</span><strong>{{ planner.planned.refuels }}</strong></li>
        <li><span>Distance</span><strong>{{ formatLy(Math.round(planner.planned.distanceLy)) }}</strong></li>
      </ul>
      <div class="actions">
        <button type="button" :aria-busy="creating" :disabled="creating" @click="create">Créer l'itinéraire</button>
        <small class="muted">Effacé tout seul à l'arrivée.</small>
      </div>
    </section>
  </div>
</template>

<style lang="scss" scoped>
.page { display: grid; gap: 0.75rem; }

.card {
  display: grid;
  gap: 0.9rem;
  min-width: 0;
  margin: 0;
  padding: 0.9rem 1rem;
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-muted-border-color);
  border-radius: var(--pico-border-radius);
}

.systems { display: grid; gap: 0.6rem; max-width: 26rem; }

.systems label {
  margin: 0;
  color: var(--pico-muted-color);
  font-size: 0.75rem;

  > small { display: block; margin-top: 0.15rem; font-size: 0.7rem; }
}

.options { display: flex; flex-wrap: wrap; gap: 0.4rem 1.5rem; }
.options label { margin: 0; font-size: 0.85rem; }

h5 { margin: 0; font-size: 0.9rem; font-weight: 600; }

.totals {
  display: flex;
  flex-wrap: wrap;
  gap: 0.6rem 2rem;
  margin: 0;
  padding: 0;
  font-variant-numeric: tabular-nums;

  li { display: grid; gap: 0.1rem; margin: 0; list-style: none; }
  span { color: var(--pico-muted-color); font-size: 0.75rem; }
  strong { font-size: 1.1rem; }
}

.actions { display: flex; flex-wrap: wrap; align-items: center; gap: 0.5rem; }
.actions button { width: auto; margin: 0; padding: 0.4rem 1rem; font-size: 0.82rem; }
.muted { margin: 0; color: var(--pico-muted-color); font-size: 0.8rem; }
</style>
