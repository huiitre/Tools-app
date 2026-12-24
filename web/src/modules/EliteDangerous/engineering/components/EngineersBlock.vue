<script setup lang="ts">
import { computed, watch } from 'vue'
import toast from '@/services/toast'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { useEngineeringStore } from '../store/engineering.store'
import { useEngineeringPlanStore } from '../store/engineeringPlan.store'
import { useShipBuildsStore } from '../store/shipBuilds.store'
import type { CraftWish, EngineerCard, EngineeringFleet, ShoppingCraft, WishlistLine } from '../types/engineering.types'
import { craftName, standingLabel } from '../utils/engineeringLabels'
import { distanceLabel, ENGINEER_STEPS, remainingSteps } from '../utils/engineerSteps'
import { lineShipLabel } from '../utils/shipBuild'

// Ordre de passage pour la wishlist, déblocages qu'elle demande, et où en est le commandant avec chaque ingénieur.
const props = defineProps<{ lines: WishlistLine[]; crafts: CraftWish[]; fleet: EngineeringFleet }>()

const store = useEngineeringPlanStore()
const shipBuilds = useShipBuildsStore()
const engineering = useEngineeringStore()
const navigation = useNavigationStore()

const plan = computed(() => store.engineerPlans.find(candidate => candidate.commanderFid === props.fleet.commanderFid) ?? null)
const cards = computed(() => plan.value?.engineers ?? [])
const groups = computed(() => [
  { label: 'Ingénieurs de vaisseau', icon: 'mdi-rocket-launch-outline', cards: cards.value.filter(card => !card.odyssey) },
  { label: 'Ingénieurs à pied', icon: 'mdi-account-hard-hat', cards: cards.value.filter(card => card.odyssey) },
])
const visits = computed(() => (plan.value?.visits ?? []).flatMap((visit) => {
  const card = cardOf(visit.engineer)
  return card ? [{ ...visit, card }] : []
}))
const unlocks = computed(() => (plan.value?.unlocks ?? []).flatMap((unlock) => {
  const card = cardOf(unlock.engineer)
  return card ? [{ ...unlock, card }] : []
}))

const cardOf = (name: string) => cards.value.find(card => card.name === name)

const standing = (card: EngineerCard) =>
  standingLabel(props.fleet.engineers?.engineers.find(engineer => engineer.name === card.name))

const place = (card: EngineerCard) => [card.system, card.base].filter(Boolean).join(' · ')

// « Mandalay : Increased FSD Range » pour une ligne de vaisseau, le nom de la recette sinon.
function jobLabels(lineIds: number[], crafts: ShoppingCraft[]): string[] {
  const lines = lineIds.flatMap((id) => {
    const line = props.lines.find(candidate => candidate.id === id)
    return line ? [`${lineShipLabel(line, props.fleet, shipBuilds.builds)} : ${line.blueprint ?? line.experimental}`] : []
  })
  return [...lines, ...crafts.map(craftName)]
}

// Wishlist changée, stock et rangs relus en jeu, ou nouveau système.
watch([() => props.lines, () => props.crafts, () => engineering.states, () => navigation.currentSystem], async () => {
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

      <section v-for="group in groups" :key="group.label" class="card">
        <h4><i class="mdi" :class="group.icon" aria-hidden="true" />{{ group.label }}</h4>
        <ul>
          <li v-for="card in group.cards" :key="card.name">
            <div class="who">
              <span>{{ card.name }}</span>
              <small>{{ place(card) }} · {{ distanceLabel(card.distance) }}<template v-if="card.permitRequired"> · permis</template></small>
            </div>
            <div class="what"><small>{{ remainingSteps(card, cards)[0] }}</small></div>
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
small { font-size: 0.75rem; }
small:not(.ready, .lacking) { color: var(--pico-muted-color); }
</style>
