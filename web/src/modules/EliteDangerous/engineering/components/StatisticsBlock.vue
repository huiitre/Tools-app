<script setup lang="ts">
import { computed, ref } from 'vue'
import type { ShipStatistics } from '../types/outfitting.types'
import { statisticGroups } from '../utils/shipStatistics'

// Fiche chiffrée d'un vaisseau équipé, en bandeau, avec l'écart au vaisseau comparé s'il y en a un.
// statistics null : en cours de chargement, le bandeau garde sa place.
const props = defineProps<{ statistics: ShipStatistics | null; baseline?: ShipStatistics | null; baselineLabel?: string; busy?: boolean }>()

const DETAILS_KEY = 'elite.engineering.statisticDetails'

const allGroups = computed(() => props.statistics ? statisticGroups(props.statistics, props.baseline ?? null) : [])
const open = ref(localStorage.getItem(DETAILS_KEY) === 'true')
const hiddenChanges = computed(() => open.value ? 0 : allGroups.value.flatMap(group => group.rows).filter(row => row.detail && row.change).length)

// Sans les détails, la coque tient sous le bouclier : tout reste sur une ligne, même avec des armes.
const columns = computed(() => {
  if (open.value) return allGroups.value.map(group => [group])
  const groups = allGroups.value.map(group => ({ ...group, rows: group.rows.filter(row => !row.detail) }))
  const hull = groups.find(group => group.title === 'Coque')
  if (!hull || !groups.some(group => group.title === 'Bouclier')) return groups.map(group => [group])
  return groups.filter(group => group !== hull).map(group => group.title === 'Bouclier' ? [group, hull] : [group])
})

function toggle() {
  open.value = !open.value
  localStorage.setItem(DETAILS_KEY, String(open.value))
}
</script>

<template>
  <section class="card statistics" :class="{ busy }" :aria-busy="!statistics">
    <template v-if="statistics">
      <div class="head">
        <h5>{{ baseline && baselineLabel ? baselineLabel : 'Statistiques' }}</h5>
        <button type="button" class="option" :class="{ active: open }" :aria-expanded="open" title="Résistances et dégâts par type" @click="toggle">
          Détails<template v-if="hiddenChanges"> · {{ hiddenChanges }} écart{{ hiddenChanges > 1 ? 's' : '' }}</template>
        </button>
      </div>
      <div class="groups">
        <div v-for="column in columns" :key="column[0].title" class="column">
          <div v-for="group in column" :key="group.title" class="group">
            <h4><i class="mdi" :class="group.icon" aria-hidden="true" />{{ group.title }}</h4>
            <dl>
              <div v-for="row in group.rows" :key="row.label">
                <dt>{{ row.label }}</dt>
                <dd>
                  <span :class="{ lacking: row.alert }">{{ row.value }}</span>
                  <span v-if="row.change" class="change" :class="row.change.better ? 'ready' : 'worse'">{{ row.change.text }}</span>
                </dd>
              </div>
            </dl>
          </div>
        </div>
      </div>
    </template>
  </section>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

.statistics { position: relative; min-height: 10.5rem; }
.busy { opacity: 0.6; }

.head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
  margin-bottom: 0.4rem;

  h5 { margin: 0; }
  .option { margin-left: auto; padding-block: 0.1rem; }
}

.groups { display: flex; flex-wrap: wrap; justify-content: space-between; gap: 0.75rem 1.1rem; }
.group + .group { margin-top: 0.5rem; }
dl { margin: 0; }

dl div {
  display: flex;
  align-items: baseline;
  justify-content: space-between;
  gap: 0.75rem;
  padding: 0.1rem 0;
  font-size: 0.78rem;
}

dt { color: var(--pico-muted-color); font-weight: 400; }
dd { margin: 0; text-align: right; font-variant-numeric: tabular-nums; white-space: nowrap; }
.change { margin-left: 0.4rem; font-weight: 600; }

@media (max-width: 760px) { .column { flex: 1 1 100%; } }
</style>
