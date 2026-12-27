<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import toast from '@/services/toast'
import { useCommanderStore } from '@/modules/EliteDangerous/commander/store/commander.store'
import { useCommanderSyncStore } from '@/modules/EliteDangerous/commander/store/commanderSync.store'
import { useEngineersStore } from '@/modules/EliteDangerous/commander/store/engineers.store'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { useFleetStore } from '@/modules/EliteDangerous/ship/store/fleet.store'
import { useEngineeringPlanStore } from '../store/engineeringPlan.store'
import { useShipBuildsStore } from '../store/shipBuilds.store'
import type { CraftWish, EngineerCard, ShoppingCraft, WishlistLine } from '../types/engineering.types'
import { craftName, standingLabel } from '../utils/engineeringLabels'
import { distanceLabel, ENGINEER_STEPS, remainingSteps } from '../utils/engineerSteps'
import { engineerWorks, searchEngineers } from '../utils/engineerWorks'
import { lineShipLabel } from '../utils/shipBuild'
import EngineerWorks from './EngineerWorks.vue'

// Ordre de passage pour la wishlist, déblocages qu'elle demande, et où en est le commandant avec chaque ingénieur.
const props = defineProps<{ lines: WishlistLine[]; crafts: CraftWish[] }>()

const store = useEngineeringPlanStore()
const shipBuilds = useShipBuildsStore()
const commander = useCommanderStore()
const sync = useCommanderSyncStore()
const engineers = useEngineersStore()
const fleet = useFleetStore()
const navigation = useNavigationStore()

const plan = computed(() => store.engineerPlans.find(candidate => candidate.commanderFid === commander.shownFid) ?? null)
const cards = computed(() => plan.value?.engineers ?? [])
const search = ref('')
const entries = computed(() => cards.value.map(card => ({ card, works: engineerWorks(card.name, store.blueprints, store.crafts) })))
const found = computed(() => searchEngineers(entries.value, search.value))
const groups = computed(() => [
  { label: 'Ingénieurs de vaisseau', icon: 'mdi-rocket-launch-outline', entries: found.value.filter(({ card }) => !card.odyssey) },
  { label: 'Ingénieurs à pied', icon: 'mdi-account-hard-hat', entries: found.value.filter(({ card }) => card.odyssey) },
].filter(group => group.entries.length > 0))
const visits = computed(() => (plan.value?.visits ?? []).flatMap((visit) => {
  const card = cardOf(visit.engineer)
  return card ? [{ ...visit, card }] : []
}))
const unlocks = computed(() => (plan.value?.unlocks ?? []).flatMap((unlock) => {
  const card = cardOf(unlock.engineer)
  return card ? [{ ...unlock, card }] : []
}))

// Ingénieur dont les plans sont dépliés, un seul à la fois.
const opened = ref<string | null>(null)

const cardOf = (name: string) => cards.value.find(card => card.name === name)

const standing = (card: EngineerCard) =>
  standingLabel(engineers.engineers.find(engineer => engineer.name === card.name))

const place = (card: EngineerCard) => [card.system, card.base].filter(Boolean).join(' · ')

// « Mandalay : Increased FSD Range » pour une ligne de vaisseau, le nom de la recette sinon.
function jobLabels(lineIds: number[], crafts: ShoppingCraft[]): string[] {
  const lines = lineIds.flatMap((id) => {
    const line = props.lines.find(candidate => candidate.id === id)
    return line ? [`${lineShipLabel(line, fleet.ships, shipBuilds.builds)} : ${line.blueprint ?? line.experimental}`] : []
  })
  return [...lines, ...crafts.map(craftName)]
}

// Wishlist changée, stock et rangs enregistrés, ou nouveau système.
watch([() => props.lines, () => props.crafts, () => sync.saved, () => navigation.currentSystem], async () => {
  try {
    await store.loadEngineerPlans(navigation.currentSystem)
  } catch {
    toast.error('Erreur lors du calcul de l\'ordre de passage')
  }
}, { immediate: true })
</script>

<template>
  <div class="column" :aria-busy="plan === null">
    <template v-if="plan">
      <section class="card">
        <h4>
          <i class="mdi mdi-map-marker-path" aria-hidden="true" />Ordre de passage
          <small>depuis {{ navigation.currentSystem?.name ?? 'Sol (position inconnue)' }}</small>
        </h4>
        <p v-if="visits.length === 0" class="muted">Aucune ligne de la wishlist n'est faisable chez un ingénieur débloqué.</p>
        <ol v-else>
          <li v-for="visit in visits" :key="visit.engineer">
            <div class="who">
              <span>{{ visit.engineer }}</span>
              <small>{{ place(visit.card) }} · {{ distanceLabel(visit.distance) }}</small>
            </div>
            <div class="what">
              <span v-for="(label, index) in jobLabels(visit.lineIds, visit.crafts)" :key="index">{{ label }}</span>
              <small>{{ standing(visit.card) }}</small>
            </div>
            <small v-if="visit.missing > 0" class="lacking">manque {{ visit.missing }} unité{{ visit.missing > 1 ? 's' : '' }}</small>
            <small v-else class="ready"><i class="mdi mdi-check" aria-hidden="true" /> matériaux réunis</small>
          </li>
        </ol>
      </section>

      <section v-if="unlocks.length > 0" class="card">
        <h4><i class="mdi mdi-lock-open-variant-outline" aria-hidden="true" />À débloquer pour la wishlist <small>du plus rapide au plus long</small></h4>
        <ol>
          <li v-for="unlock in unlocks" :key="unlock.engineer">
            <div class="who">
              <span>{{ unlock.engineer }}</span>
              <small>{{ place(unlock.card) }} · {{ distanceLabel(unlock.card.distance) }}<template v-if="unlock.card.permitRequired"> · permis</template></small>
            </div>
            <div class="what">
              <span v-if="unlock.card.step === ENGINEER_STEPS.done">Atteindre le rang 3 ou 4 <small>(rang {{ unlock.card.rank ?? 0 }})</small></span>
              <span v-for="step in remainingSteps(unlock.card, cards)" :key="step">{{ step }}</span>
              <small v-if="unlock.lineIds.length + unlock.crafts.length > 0">
                Pour {{ jobLabels(unlock.lineIds, unlock.crafts).join(', ') }}
              </small>
              <small v-else>Prérequis du suivant</small>
            </div>
            <small>{{ standing(unlock.card) }}</small>
          </li>
        </ol>
      </section>

      <input v-model="search" type="search" placeholder="Module, ingénieur, système…" aria-label="Rechercher un ingénieur">
      <p v-if="groups.length === 0" class="muted">Aucun ingénieur trouvé.</p>

      <section v-for="group in groups" :key="group.label" class="card">
        <h4><i class="mdi" :class="group.icon" aria-hidden="true" />{{ group.label }}</h4>
        <ul>
          <li v-for="{ card, works } in group.entries" :key="card.name">
            <div class="who">
              <button type="button" class="toggle" :aria-expanded="opened === card.name" title="Plans et effets expérimentaux" @click="opened = opened === card.name ? null : card.name">
                {{ card.name }}<i class="mdi" :class="opened === card.name ? 'mdi-chevron-up' : 'mdi-chevron-down'" aria-hidden="true" />
              </button>
              <small>{{ place(card) }} · {{ distanceLabel(card.distance) }}<template v-if="card.permitRequired"> · permis</template></small>
            </div>
            <div class="what">
              <EngineerWorks :works="works" :open="opened === card.name" />
              <small v-if="card.step !== ENGINEER_STEPS.done">{{ remainingSteps(card, cards)[0] }}</small>
            </div>
            <small :class="{ ready: card.step === ENGINEER_STEPS.done, lacking: card.step === ENGINEER_STEPS.barred }">{{ standing(card) }}</small>
          </li>
        </ul>
      </section>
    </template>
  </div>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

.column { display: grid; gap: 0.75rem; min-width: 0; }

input[type='search'] {
  width: 16rem;
  max-width: 100%;
  height: 2rem;
  margin: 0;
  padding-block: 0;
  font-size: 0.8rem;
}

ol, ul { margin: 0; padding: 0; counter-reset: stop; }

li {
  display: grid;
  grid-template-columns: 18rem minmax(0, 1fr) auto;
  gap: 0.2rem 1rem;
  margin: 0;
  padding: 0.4rem 0;
  font-size: 0.83rem;
  line-height: 1.45;
  list-style: none;
  border-top: 1px solid var(--pico-muted-border-color);

  @media (max-width: 700px) { grid-template-columns: minmax(0, 1fr); }
}

ol li { counter-increment: stop; }
ol .who > span::before { content: counter(stop) '. '; color: var(--pico-primary); }
.who, .what { display: flex; flex-direction: column; min-width: 0; }

.toggle {
  align-self: flex-start;
  width: auto;
  margin: 0;
  padding: 0;
  color: inherit;
  font-size: inherit;
  font-weight: inherit;
  line-height: inherit;
  text-align: left;
  background: none;
  border: none;
  box-shadow: none;

  i { margin-left: 0.25rem; color: var(--pico-muted-color); }
}

small { font-size: 0.75rem; }
small:not(.ready, .lacking) { color: var(--pico-muted-color); }
</style>
