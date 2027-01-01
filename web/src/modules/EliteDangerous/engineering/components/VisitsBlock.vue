<script setup lang="ts">
import { computed } from 'vue'
import { useEngineersStore } from '@/modules/EliteDangerous/commander/store/engineers.store'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { useFleetStore } from '@/modules/EliteDangerous/ship/store/fleet.store'
import { useEngineeringPlanStore } from '../store/engineeringPlan.store'
import { useShipBuildsStore } from '../store/shipBuilds.store'
import type { EngineerPlan, EngineerVisit, ShoppingList, WishlistLine } from '../types/engineering.types'
import { craftName, improvementLabel, lineLabel, standingLabel } from '../utils/engineeringLabels'
import { distanceLabel } from '../utils/engineerSteps'
import { craftId, useWishlistRemoval } from '../useWishlistRemoval'
import { lineShipLabel } from '../utils/shipBuild'
import CopySystemButton from './CopySystemButton.vue'
import ReadinessLabel from './ReadinessLabel.vue'

// Ordre de passage chez les ingénieurs pour l'onglet choisi, un vaisseau après l'autre. Cocher une ligne la retire de la wishlist.
const props = defineProps<{ plan: EngineerPlan; list: ShoppingList; lines: WishlistLine[]; canEdit: boolean }>()

const engineers = useEngineersStore()
const plans = useEngineeringPlanStore()
const navigation = useNavigationStore()
const fleet = useFleetStore()
const shipBuilds = useShipBuildsStore()
const { removing, removeLine, removeCraft } = useWishlistRemoval()

const ships = computed(() => {
  const keys = [...new Set(props.plan.visits.map(shipKey))]
  return keys.map((key) => {
    const visits = props.plan.visits.filter(visit => shipKey(visit) === key)
    return { key, label: shipLabel(visits[0]), stops: visits.map(stop) }
  })
})

const shipKey = (visit: EngineerVisit) => `${visit.shipId}-${visit.buildId}`

function shipLabel(visit: EngineerVisit): string {
  const line = props.lines.find(candidate => candidate.id === visit.lineIds[0])
  return line && (visit.shipId !== null || visit.buildId !== null) ? lineShipLabel(line, fleet.ships, shipBuilds.builds) : 'Hors vaisseau'
}

function stop(visit: EngineerVisit) {
  const card = props.plan.engineers.find(candidate => candidate.name === visit.engineer)
  const works = [
    ...visit.lineIds.flatMap((id) => {
      const line = props.lines.find(candidate => candidate.id === id)
      const shopping = props.list.lines.find(candidate => candidate.lineId === id)
      return line && shopping ? [{ id, remove: () => removeLine(id), label: lineLabel(line, plans.blueprints), grade: shopping.topGrade, experimental: line.blueprint && line.experimental && improvementLabel(plans.blueprints, line.target, line.experimental), readiness: shopping.readiness }] : []
    }),
    ...visit.crafts.map(craft => ({ id: craftId(craft), remove: () => removeCraft(props.plan.commanderFid, craft), label: craftName(craft), grade: null, experimental: null, readiness: craft.readiness })),
  ]
  return {
    ...visit,
    system: card?.system ?? null,
    base: card?.base ?? null,
    standing: standingLabel(engineers.engineers.find(engineer => engineer.name === visit.engineer)),
    works,
  }
}
</script>

<template>
  <section class="card">
    <h4>
      <i class="mdi mdi-map-marker-path" aria-hidden="true" />Ordre de passage
      <small>depuis {{ navigation.currentSystem?.name ?? 'Sol (position inconnue)' }}</small>
    </h4>
    <p v-if="ships.length === 0" class="muted">Rien à faire chez un ingénieur débloqué.</p>
    <div v-for="ship in ships" :key="ship.key" class="ship">
      <h5 v-if="ships.length > 1">{{ ship.label }}</h5>
      <ol>
        <li v-for="visit in ship.stops" :key="visit.engineer">
          <div class="who">
            <span class="engineer"><CopySystemButton :system="visit.system" :label="visit.engineer" /></span>
            <small>{{ [visit.system, visit.base].filter(Boolean).join(' · ') }} · {{ distanceLabel(visit.distance) }}</small>
            <small>{{ visit.standing }}</small>
          </div>
          <div class="what">
            <div v-for="work in visit.works" :key="work.id" class="work">
              <input
                v-if="canEdit"
                type="checkbox"
                title="Fait : retirer de la wishlist"
                :aria-label="`Fait : ${work.label}`"
                :checked="removing === work.id"
                :disabled="removing !== null"
                @change="work.remove()"
              >
              <ReadinessLabel :label="work.label" :grade="work.grade" :readiness="work.readiness" :lines="lines">
                <span v-if="work.experimental" class="experimental"> + {{ work.experimental }}</span>
              </ReadinessLabel>
            </div>
          </div>
          <small :class="visit.ready > 0 ? 'ready' : 'lacking'">{{ visit.ready }} prêt{{ visit.ready > 1 ? 's' : '' }} sur {{ visit.works.length }}</small>
        </li>
      </ol>
    </div>
  </section>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

.ship + .ship { margin-top: 0.8rem; }
ol { margin: 0; padding: 0; counter-reset: stop; }

li {
  display: grid;
  grid-template-columns: 15rem minmax(0, 1fr) auto;
  gap: 0.2rem 1rem;
  margin: 0;
  padding: 0.4rem 0;
  font-size: 0.83rem;
  line-height: 1.45;
  list-style: none;
  border-top: 1px solid var(--pico-muted-border-color);
  counter-increment: stop;

  @media (max-width: 700px) { grid-template-columns: minmax(0, 1fr); }
}

.engineer::before { content: counter(stop) '. '; color: var(--pico-primary); }
.who, .what { display: flex; flex-direction: column; min-width: 0; }
.what { gap: 0.25rem; }
.work { display: flex; align-items: flex-start; gap: 0.5rem; }
input { flex: none; margin: 0.1rem 0 0; }
small { font-size: 0.75rem; }
small:not(.ready, .lacking) { color: var(--pico-muted-color); }
</style>
