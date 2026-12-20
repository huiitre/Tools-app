<script setup lang="ts">
import { computed } from 'vue'
import { allSpecies, REGION_NAMES } from '@/modules/EliteDangerous/exobiology/utils/exobioKnowledge'
import { regionSpecies } from '@/modules/EliteDangerous/exobiology/utils/regionSpecies'
import type { Species } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'
import { formatCredits } from '@/modules/EliteDangerous/shared/utils/formatCredits'
import { LANDMARKS, type Landmark } from '../utils/landmarks'

// Détail d'une région galactique : ses points d'intérêt et les espèces qui dépendent de la région.
const props = defineProps<{
  regionId: number
}>()

const emit = defineEmits<{
  focus: [landmark: Landmark]
  close: []
}>()

const name = computed(() => REGION_NAMES[props.regionId] ?? `Région ${props.regionId}`)
const landmarks = computed(() => LANDMARKS.filter(landmark => landmark.region === props.regionId))
const genera = computed(() => regionSpecies(allSpecies(), props.regionId))

const columns = computed(() => [
  {
    key: 'possible',
    title: 'Possibles ici',
    icon: 'mdi-check-circle',
    genera: genera.value.filter(genus => genus.possible.length > 0).map(genus => ({ genus: genus.genus, species: genus.possible })),
  },
  {
    key: 'impossible',
    title: 'Impossibles ici',
    icon: 'mdi-close-circle',
    genera: genera.value.filter(genus => genus.impossible.length > 0).map(genus => ({ genus: genus.genus, species: genus.impossible })),
  },
])

function count(groups: { species: Species[] }[]): number {
  return groups.reduce((total, group) => total + group.species.length, 0)
}

// « Stratum Cucumisis » sous le genre Stratum s'affiche « Cucumisis » ; « Croceum Anemone » reste entier.
function shortName(species: Species): string {
  return species.name.startsWith(`${species.genus} `) ? species.name.slice(species.genus.length + 1) : species.name
}
</script>

<template>
  <aside class="region-detail">
    <header class="detail-header">
      <div>
        <span class="eyebrow">Région {{ regionId }}</span>
        <h4>{{ name }}</h4>
      </div>
      <button type="button" class="close" title="Fermer" @click="emit('close')"><i class="mdi mdi-close" /></button>
    </header>

    <div v-if="landmarks.length > 0" class="landmarks">
      <button v-for="landmark in landmarks" :key="landmark.key" type="button" class="chip" :title="landmark.detail" @click="emit('focus', landmark)">
        <i :class="['mdi', landmark.icon]" aria-hidden="true" /> {{ landmark.label }}
      </button>
    </div>

    <p class="hint">Espèces qui ne poussent que dans certaines régions de la galaxie ; toutes les autres sont possibles partout.</p>

    <div class="columns">
      <section v-for="column in columns" :key="column.key" class="column" :class="column.key">
        <h5><i :class="['mdi', column.icon]" aria-hidden="true" /> {{ column.title }} <span class="count">{{ count(column.genera) }}</span></h5>
        <p v-if="column.genera.length === 0" class="empty">Aucune.</p>
        <div v-for="group in column.genera" :key="group.genus" class="genus">
          <span class="genus-name">{{ group.genus }}</span>
          <ul>
            <li v-for="species in group.species" :key="species.name" :title="species.name">
              <span class="species-name">{{ shortName(species) }}</span>
              <span class="value">{{ formatCredits(species.value) }}</span>
            </li>
          </ul>
        </div>
      </section>
    </div>
  </aside>
</template>

<style lang="scss" scoped>
.region-detail {
  --possible-color: #4cd98a;
  --impossible-color: #ff6b6b;

  display: flex;
  flex-direction: column;
  gap: 0.75rem;
  padding: 0.9rem 1rem;
  font-size: 0.8rem;
  background: var(--pico-card-sectioning-background-color);
  border: 1px solid var(--pico-muted-border-color);
  border-radius: var(--pico-border-radius);
}

.detail-header {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 0.5rem;

  h4 { margin: 0; font-size: 1.15rem; line-height: 1.2; }
}

.eyebrow {
  font-size: 0.7rem;
  text-transform: uppercase;
  letter-spacing: 0.06em;
  color: var(--pico-muted-color);
}

.close {
  margin: 0;
  padding: 0.1rem 0.3rem;
  color: var(--pico-muted-color);
  background: transparent;
  border: 0;

  &:hover { color: inherit; }
}

.landmarks {
  display: flex;
  flex-wrap: wrap;
  gap: 0.35rem;
}

.chip {
  display: inline-flex;
  align-items: center;
  gap: 0.3rem;
  margin: 0;
  padding: 0.15rem 0.55rem;
  font-size: 0.78rem;
  color: inherit;
  background: transparent;
  border: 1px solid var(--pico-muted-border-color);
  border-radius: 999px;

  i { color: var(--landmark-color); }
  &:hover { border-color: var(--landmark-color); }
}

.hint, .empty {
  margin: 0;
  font-size: 0.75rem;
  color: var(--pico-muted-color);
}

// Possibles et impossibles côte à côte s'il y a la place, l'un sous l'autre sinon.
.columns {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(11rem, 1fr));
  gap: 0.75rem;
}

.column {
  display: flex;
  flex-direction: column;
  gap: 0.6rem;
  padding: 0.6rem 0.7rem;
  background: var(--pico-card-background-color);
  border-top: 2px solid var(--column-color);
  border-radius: var(--pico-border-radius);

  &.possible { --column-color: var(--possible-color); }
  &.impossible { --column-color: var(--impossible-color); }

  h5 {
    display: flex;
    align-items: center;
    gap: 0.35rem;
    margin: 0;
    font-size: 0.78rem;
    font-weight: 600;
    text-transform: uppercase;
    letter-spacing: 0.04em;

    i { color: var(--column-color); }
  }
}

.count {
  margin-left: auto;
  padding: 0 0.45rem;
  font-size: 0.72rem;
  color: var(--column-color);
  border: 1px solid var(--column-color);
  border-radius: 999px;
}

.genus {
  display: flex;
  flex-direction: column;
  gap: 0.15rem;

  ul { margin: 0; padding: 0; }

  li {
    display: flex;
    justify-content: space-between;
    gap: 0.5rem;
    margin: 0;
    padding: 0.1rem 0 0.1rem 0.6rem;
    list-style: none;
    border-left: 1px solid var(--pico-muted-border-color);
  }
}

.genus-name {
  font-size: 0.72rem;
  font-weight: 600;
  text-transform: uppercase;
  letter-spacing: 0.04em;
  color: var(--pico-muted-color);
}

.species-name {
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.value {
  white-space: nowrap;
  font-variant-numeric: tabular-nums;
  color: var(--pico-muted-color);
}

.impossible .species-name { color: var(--pico-muted-color); }
</style>
