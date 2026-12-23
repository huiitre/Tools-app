<script setup lang="ts">
import { ref } from 'vue'
import toast from '@/services/toast'
import { shipTypeLabel } from '@/modules/EliteDangerous/ship/utils/shipNames'
import { useEngineeringPlanStore } from '../store/engineeringPlan.store'
import type { EngineeringFleet, WishlistLine } from '../types/engineering.types'
import { slotLabel } from '../utils/engineeringLabels'

const props = defineProps<{ lines: WishlistLine[]; fleet: EngineeringFleet; canEdit: boolean }>()

const store = useEngineeringPlanStore()
const removing = ref<number | null>(null)

function shipLabel(line: WishlistLine): string {
  if (line.shipId === null) return 'Hors vaisseau'
  const ship = props.fleet.ships.find(candidate => candidate.shipId === line.shipId)
  if (!ship) return 'Vaisseau vendu'
  return `${shipTypeLabel(ship.type)}${ship.ident ? ` ${ship.ident}` : ''}`
}

const wantedGrades = (line: WishlistLine) =>
  line.rolls.map((rolls, index) => ({ grade: index + 1, rolls })).filter(entry => entry.rolls > 0)

async function remove(line: WishlistLine) {
  removing.value = line.id
  try {
    await store.removeLine(line.id)
  } catch {
    toast.error('Erreur lors du retrait de la ligne')
  } finally {
    removing.value = null
  }
}
</script>

<template>
  <section class="card wishlist">
    <h4><i class="mdi mdi-star" aria-hidden="true" />Wishlist <span class="count">{{ lines.length }}</span></h4>
    <div v-if="lines.length === 0" class="empty">
      <i class="mdi mdi-star-outline" aria-hidden="true" />
      <small>Clique sur un module pour planifier son amélioration.</small>
    </div>
    <ul v-else class="lines">
      <li v-for="line in lines" :key="line.id" class="line">
        <div class="body">
          <strong>{{ line.blueprint ?? line.experimental }}</strong>
          <div class="chips">
            <span v-for="entry in wantedGrades(line)" :key="entry.grade" class="grade-badge" :class="`g${entry.grade}`">
              G{{ entry.grade }}<small v-if="entry.rolls > 1">×{{ entry.rolls }}</small>
            </span>
            <span v-if="line.blueprint && line.experimental" class="tag experimental">
              <i class="mdi mdi-flask-outline" aria-hidden="true" />{{ line.experimental }}
            </span>
          </div>
          <small class="meta">{{ shipLabel(line) }}<template v-if="line.slot"> · {{ slotLabel(line.slot) }}</template></small>
        </div>
        <button
          v-if="canEdit"
          type="button"
          class="remove"
          title="Retirer de la wishlist"
          :aria-busy="removing === line.id"
          :disabled="removing !== null"
          @click="remove(line)"
        >
          <i class="mdi mdi-close" aria-hidden="true" />
        </button>
      </li>
    </ul>
  </section>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

.wishlist { position: sticky; top: 1rem; }

.count {
  margin-left: 0.35rem;
  padding: 0 0.45rem;
  color: var(--pico-primary-inverse);
  font-size: 0.72rem;
  border-radius: 999px;
  background: var(--pico-primary);
}

.empty {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 0.3rem;
  padding: 1rem 0;
  color: var(--pico-muted-color);
  text-align: center;

  .mdi { font-size: 1.6rem; }
}

.lines { display: flex; flex-direction: column; gap: 0.45rem; margin: 0; padding: 0; }

.line {
  display: flex;
  align-items: flex-start;
  gap: 0.5rem;
  margin: 0;
  padding: 0.55rem 0.65rem;
  list-style: none;
  border: 1px solid var(--pico-muted-border-color);
  border-radius: calc(var(--pico-border-radius) * 1.5);
  background: color-mix(in srgb, var(--pico-card-background-color) 70%, var(--pico-background-color));
}

.body { display: flex; flex: 1; flex-direction: column; gap: 0.3rem; min-width: 0; font-size: 0.82rem; }
.chips { display: flex; flex-wrap: wrap; gap: 0.25rem; }
.chips small { margin-left: 0.1rem; font-size: 0.62rem; }
.meta { color: var(--pico-muted-color); font-size: 0.72rem; }

.remove {
  width: 1.7rem;
  height: 1.7rem;
  margin: 0;
  padding: 0;
  color: var(--pico-muted-color);
  font-size: 0.95rem;
  line-height: 1;
  background: none;
  border: none;
  border-radius: 50%;
  box-shadow: none;

  &:hover:not(:disabled) { color: #e5484d; background: color-mix(in srgb, #e5484d 14%, transparent); }
}
</style>
