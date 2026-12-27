<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import toast from '@/services/toast'
import { shipTypeLabel } from '@/modules/EliteDangerous/ship/utils/shipNames'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { useFrenchNamesStore } from '@/modules/EliteDangerous/frenchNames/store/frenchNames.store'
import { useEngineeringStore } from '../store/engineering.store'
import { useEngineeringPlanStore } from '../store/engineeringPlan.store'
import { useMaterialTradersStore } from '../store/materialTraders.store'
import { useShipBuildsStore } from '../store/shipBuilds.store'
import type { CraftWish, EngineeringFleet, WishlistLine } from '../types/engineering.types'
import { SHOPPING_FAMILIES } from '../utils/engineeringLabels'
import TradesBlock from './TradesBlock.vue'
import WishlistBlock from './WishlistBlock.vue'

// Liste de courses : matériaux de la wishlist comparés au stock, et ingénieurs de chaque ligne.
const props = defineProps<{ lines: WishlistLine[]; crafts: CraftWish[]; fleet: EngineeringFleet; canEdit: boolean }>()
const emit = defineEmits<{ edit: [line: WishlistLine] }>()

const store = useEngineeringPlanStore()
const engineering = useEngineeringStore()
const frenchNames = useFrenchNamesStore()
const shipBuilds = useShipBuildsStore()
const navigation = useNavigationStore()
const traders = useMaterialTradersStore()
// Filtre : un vaisseau ou un projet, jamais les deux.
const shipId = ref<number | null>(null)
const buildId = ref<number | null>(null)
const unfiltered = computed(() => shipId.value === null && buildId.value === null)
const ONLY_MISSING_KEY = 'elite.engineering.onlyMissing'
const onlyMissing = ref(localStorage.getItem(ONLY_MISSING_KEY) === 'true')
watch(onlyMissing, value => localStorage.setItem(ONLY_MISSING_KEY, String(value)))

const ships = computed(() => props.fleet.ships.filter(ship => props.lines.some(line => line.shipId === ship.shipId)))
const builds = computed(() => shipBuilds.builds.filter(build => props.lines.some(line => line.buildId === build.id)))
const shownLines = computed(() => props.lines.filter(line => buildId.value !== null
  ? line.buildId === buildId.value
  : shipId.value === null || line.shipId === shipId.value))
const list = computed(() => store.shoppingLists.find(candidate => candidate.commanderFid === props.fleet.commanderFid) ?? null)
const materials = computed(() => list.value?.materials ?? [])
const ready = computed(() => materials.value.filter(material => material.missing === 0).length)
const missingUnits = computed(() => materials.value.reduce((sum, material) => sum + material.missing, 0))
const families = computed(() => SHOPPING_FAMILIES
  .map(entry => {
    const all = materials.value.filter(material => material.family === entry.family)
    return {
      ...entry,
      total: all.length,
      materials: onlyMissing.value ? all.filter(material => material.missing > 0) : all,
    }
  })
  .filter(entry => entry.total > 0))

function filter(ship: number | null, build: number | null) {
  shipId.value = ship
  buildId.value = build
}

// Dernière ligne d'un vaisseau ou d'un projet retirée : son filtre n'existe plus.
watch(ships, (now) => {
  if (shipId.value !== null && !now.some(ship => ship.shipId === shipId.value)) shipId.value = null
})
watch(builds, (now) => {
  if (buildId.value !== null && !now.some(build => build.id === buildId.value)) buildId.value = null
})

// Wishlist changée, autre vaisseau choisi, stock et rangs relus en jeu, ou noms français appris.
watch([() => props.lines, () => props.crafts, shipId, buildId, () => engineering.states, () => frenchNames.learned], async () => {
  try {
    await store.loadShoppingLists(shipId.value, buildId.value)
  } catch {
    toast.error('Erreur lors du calcul de la liste de courses')
  }
}, { immediate: true })
// Échanges à faire changés sans avoir bougé ; un saut est suivi par le journal.
watch(() => list.value?.trades.map(trade => trade.family).join(), (families) => {
  if (families) void traders.load(navigation.currentSystem)
}, { immediate: true })
</script>

<template>
  <section v-if="lines.length === 0 && crafts.length === 0" class="card empty">
    <strong>Wishlist vide</strong>
    <small>Clique sur un module dans « Vaisseaux », ou choisis une recette dans « Autres recettes ».</small>
  </section>

  <template v-else>
    <div class="toolbar">
      <div class="options">
        <button type="button" class="option" :class="{ active: unfiltered }" @click="filter(null, null)">Tout</button>
        <button
          v-for="ship in ships"
          :key="ship.shipId"
          type="button"
          class="option"
          :class="{ active: shipId === ship.shipId }"
          @click="filter(ship.shipId, null)"
        >
          {{ shipTypeLabel(ship.type) }}
        </button>
        <button
          v-for="build in builds"
          :key="`build-${build.id}`"
          type="button"
          class="option"
          :class="{ active: buildId === build.id }"
          @click="filter(null, build.id)"
        >
          Projet {{ build.name }}
        </button>
      </div>
      <label class="only-missing"><input v-model="onlyMissing" type="checkbox"> Manquants seulement</label>
    </div>

    <div class="shopping" :aria-busy="list === null">
      <div v-if="list" class="column">
        <section class="card">
          <p class="summary">
            <span v-if="list.stockAt === null" class="warning">Stock jamais lu : lance le jeu avec Tools ouvert.</span>
            <span v-else-if="missingUnits === 0" class="ready">Tout est réuni.</span>
            <template v-else><span class="ready">{{ ready }}</span> matériaux réunis sur {{ materials.length }}, il manque <span class="lacking">{{ missingUnits }}</span> unité{{ missingUnits > 1 ? 's' : '' }}.</template>
          </p>
          <div class="families">
            <table v-for="family in families" :key="family.family">
              <colgroup><col class="grade-column"><col><col span="3" class="count-column"></colgroup>
              <thead>
                <tr><th scope="col" colspan="2"><i class="mdi" :class="family.icon" aria-hidden="true" /> {{ family.label }}</th><th scope="col">Stock</th><th scope="col">Besoin</th><th scope="col">Manque</th></tr>
              </thead>
              <tbody>
                <tr v-if="family.materials.length === 0"><td colspan="5">Rien ne manque.</td></tr>
                <tr v-for="material in family.materials" :key="material.symbol" :class="{ met: material.missing === 0 }">
                  <td class="grade" :class="`g${material.grade}`"><template v-if="material.grade">G{{ material.grade }}</template></td>
                  <td class="name" :title="material.name">{{ material.nameFr ?? material.name }}</td>
                  <td>{{ material.owned }}</td>
                  <td>{{ material.needed }}</td>
                  <td v-if="material.missing" class="missing lacking">{{ material.missing }}</td>
                  <td v-else class="ready"><i class="mdi mdi-check" aria-label="Réuni" /></td>
                </tr>
              </tbody>
            </table>
          </div>
        </section>

        <TradesBlock v-if="list.stockAt !== null" :list="list" />
      </div>

      <WishlistBlock
        :lines="shownLines"
        :crafts="unfiltered ? crafts : []"
        :fleet="fleet"
        :can-edit="canEdit"
        :shopping="list"
        @edit="emit('edit', $event)"
      />
    </div>
  </template>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

.toolbar { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: 0.5rem 1rem; }

.only-missing {
  margin: 0;
  color: var(--pico-muted-color);
  font-size: 0.8rem;

  input { width: 1rem; height: 1rem; margin: 0 0.3rem 0 0; }
}

.shopping {
  display: grid;
  grid-template-columns: minmax(0, 1fr) 18.5rem;
  align-items: start;
  gap: 0.75rem;

  @media (max-width: 1000px) { grid-template-columns: minmax(0, 1fr); }
}

.column { display: grid; gap: 0.75rem; min-width: 0; }

.summary { margin: 0 0 0.75rem; color: var(--pico-muted-color); font-size: 0.82rem; }

.families {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(19rem, 1fr));
  align-items: start;
  gap: 1.25rem 2rem;
}

table {
  width: 100%;
  margin: 0;
  font-size: 0.82rem;
  table-layout: fixed;

  th, td {
    padding: 0.3rem 0;
    text-align: right;
    background: none;
    border-bottom: 1px solid var(--pico-muted-border-color);
    font-variant-numeric: tabular-nums;
  }

  th { color: var(--pico-muted-color); font-size: 0.72rem; font-weight: 400; }
  th:first-child { color: var(--pico-color); font-size: 0.85rem; font-weight: 600; text-align: left; }
  tbody tr:last-child td { border-bottom: none; }
}

.grade-column { width: 2rem; }
.count-column { width: 3.6rem; }
td.grade { text-align: left; }
td.name { overflow: hidden; text-align: left; text-overflow: ellipsis; white-space: nowrap; }
td.missing { font-weight: 600; }
th .mdi { color: var(--pico-primary); }
.met td:not(.grade, .ready) { color: var(--pico-muted-color); }
</style>
