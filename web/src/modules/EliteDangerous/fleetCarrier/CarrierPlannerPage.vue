<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { ApiException } from '@/services/ApiException'
import toast from '@/services/toast'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { RoleCode } from '@/modules/Auth/types/auth.types'
import SystemNameField from '@/modules/EliteDangerous/search/components/SystemNameField.vue'
import PlannedRouteSummary from './components/PlannedRouteSummary.vue'
import { useCarrierPlannerStore } from './store/carrierPlanner.store'
import { useFleetCarrierStore } from './store/fleetCarrier.store'
import { formatTonnes } from './utils/carrierRoute'

// Sous-onglet « Fleet carrier » de la page Recherche : calcule une route, puis la confie à la page Fleet carrier.
const planner = useCarrierPlannerStore()
const fleetCarrier = useFleetCarrierStore()
const router = useRouter()
const canPlan = computed(() => useAuthStore().hasModuleAccess('elite_dangerous', RoleCode.USER))
const loading = ref(true)
const following = ref(false)

const carrier = computed(() => fleetCarrier.carrier)
const messageOf = (error: unknown, fallback: string) => error instanceof ApiException ? error.message : fallback

onMounted(async () => {
  try {
    await fleetCarrier.load()
  } catch {
    toast.error('Erreur lors du chargement du fleet carrier')
  } finally {
    loading.value = false
  }
})

async function plan() {
  if (!carrier.value) return
  if (!planner.arrival?.trim()) {
    toast.warning("Indique le système d'arrivée")
    return
  }
  try {
    await planner.plan(carrier.value)
  } catch (error) {
    toast.error(messageOf(error, "Erreur lors du calcul de l'itinéraire"))
  }
}

async function follow() {
  if (!carrier.value || !planner.planned) return
  if (carrier.value.route && !confirm("Remplacer l'itinéraire en cours du fleet carrier ?")) return
  following.value = true
  try {
    await fleetCarrier.followPlannedRoute(carrier.value.id, planner.planned.steps)
    planner.clearResult()
    toast.success('Itinéraire du fleet carrier suivi')
    await router.push({ name: 'elite_dangerous_fleet_carrier' })
  } catch (error) {
    toast.error(messageOf(error, "Erreur lors de l'enregistrement de l'itinéraire"))
  } finally {
    following.value = false
  }
}
</script>

<template>
  <div class="page">
    <section v-if="!carrier" class="card muted" :aria-busy="loading">
      <template v-if="!loading">Aucun fleet carrier connu : ouvre la gestion du carrier en jeu, avec Tools (application de bureau) lancé.</template>
    </section>
    <template v-else>
      <form class="card" @submit.prevent="plan">
        <div class="systems">
          <label>
            Départ
            <SystemNameField v-model="planner.origin" :placeholder="carrier.position?.systemName ?? 'Nom du système'" />
            <small v-if="carrier.position">Vide : position du carrier</small>
          </label>
          <div v-for="(stop, index) in planner.stops" :key="stop.key" class="stop">
            <label>Étape {{ index + 1 }} <SystemNameField v-model="stop.name" placeholder="Nom du système" /></label>
            <button type="button" class="plain" :aria-label="`Retirer l'étape ${index + 1}`" title="Retirer cette étape" @click="planner.removeStop(stop.key)">
              <i class="mdi mdi-close" aria-hidden="true" />
            </button>
          </div>
          <label>Arrivée <SystemNameField v-model="planner.arrival" placeholder="Nom du système" /></label>
        </div>

        <p class="muted">
          <template v-if="carrier.fuel && carrier.status">
            Réservoir {{ formatTonnes(carrier.fuel.tonnes) }} · tritium en soute {{ formatTonnes(carrier.status.holdTritium ?? 0) }} · poids à bord {{ formatTonnes(carrier.status.totalCapacity - carrier.status.freeSpace) }}
          </template>
          <template v-else>Réservoir et chargement inconnus : ouvre d'abord la gestion du carrier en jeu.</template>
        </p>

        <div class="actions">
          <button v-if="canPlan" type="submit" :aria-busy="planner.planning" :disabled="planner.planning || !carrier.fuel || !carrier.status">
            {{ planner.planning ? 'Calcul en cours' : "Calculer l'itinéraire" }}
          </button>
          <button type="button" class="outline" :disabled="!planner.canAddStop || planner.planning" @click="planner.addStop">
            <i class="mdi mdi-plus" aria-hidden="true" /> Ajouter une étape
          </button>
          <small v-if="planner.planning" class="muted">Spansh met 10 à 30 secondes selon la distance.</small>
        </div>
      </form>

      <section v-if="planner.planned" class="card">
        <PlannedRouteSummary :route="planner.planned" />
        <div class="actions">
          <button type="button" :aria-busy="following" :disabled="following" @click="follow">Suivre cet itinéraire</button>
          <small v-if="carrier.route" class="muted">Remplace l'itinéraire en cours.</small>
        </div>
      </section>
    </template>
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

label {
  margin: 0;
  color: var(--pico-muted-color);
  font-size: 0.75rem;

  > small { display: block; margin-top: 0.15rem; font-size: 0.7rem; }
}

.stop {
  display: flex;
  align-items: flex-end;
  gap: 0.3rem;

  label { flex: 1; }
  button { width: 2rem; height: 2rem; margin: 0; padding: 0; }
}

.actions { display: flex; flex-wrap: wrap; align-items: center; gap: 0.5rem; }
.actions button { width: auto; margin: 0; padding: 0.4rem 1rem; font-size: 0.82rem; }
.plain { color: var(--pico-muted-color); background: none; border-color: transparent; box-shadow: none; }
.muted { margin: 0; color: var(--pico-muted-color); font-size: 0.8rem; }
</style>
