<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { isOverlaySupported } from '@/modules/Core/Overlay/services/overlay.service'
import { displayName } from '@/modules/EliteDangerous/shared/utils/displayName'
import { useFleetStore } from '@/modules/EliteDangerous/ship/store/fleet.store'
import { shipTypeLabel } from '@/modules/EliteDangerous/ship/utils/shipNames'
import { toggleShoppingListOverlay } from '../overlay/shoppingListOverlay.bridge'
import { useEngineeringViewStore } from '../store/engineeringView.store'
import { useShipBuildsStore } from '../store/shipBuilds.store'
import { useShoppingListStore } from '../store/shoppingList.store'
import type { CraftWish, WishlistLine } from '../types/engineering.types'
import { SHOPPING_FAMILIES } from '../utils/engineeringLabels'
import TradesBlock from './TradesBlock.vue'
import VisitsBlock from './VisitsBlock.vue'
import WishlistBlock from './WishlistBlock.vue'

// Liste de courses : ordre de passage, matériaux de la wishlist comparés au stock, et ce qui est faisable.
const props = defineProps<{ lines: WishlistLine[]; crafts: CraftWish[]; canEdit: boolean }>()
const emit = defineEmits<{ edit: [line: WishlistLine] }>()

const view = useEngineeringViewStore()
const shopping = useShoppingListStore()
const fleet = useFleetStore()
const shipBuilds = useShipBuildsStore()
const overlaySupported = isOverlaySupported()
const shipId = computed(() => view.shoppingFilter.shipId)
const buildId = computed(() => view.shoppingFilter.buildId)
const ONLY_MISSING_KEY = 'elite.engineering.onlyMissing'
const onlyMissing = ref(localStorage.getItem(ONLY_MISSING_KEY) === 'true')
watch(onlyMissing, value => localStorage.setItem(ONLY_MISSING_KEY, String(value)))

const ships = computed(() => fleet.ships.filter(ship => props.lines.some(line => line.shipId === ship.shipId)))
const builds = computed(() => shipBuilds.builds.filter(build => props.lines.some(line => line.buildId === build.id)))
const shownLines = computed(() => props.lines.filter(line => buildId.value !== null
  ? line.buildId === buildId.value
  : shipId.value === null || line.shipId === shipId.value))
const materials = computed(() => shopping.list?.materials ?? [])
const ready = computed(() => materials.value.filter(material => material.missing === 0).length)
const missingUnits = computed(() => materials.value.reduce((sum, material) => sum + material.missing, 0))
// La famille la plus longue en dernier : les courtes s'empilent dans la colonne d'à côté.
const FAMILIES = [
  ...SHOPPING_FAMILIES.filter(entry => entry.family !== 'MANUFACTURED_MATERIAL'),
  ...SHOPPING_FAMILIES.filter(entry => entry.family === 'MANUFACTURED_MATERIAL'),
]
const families = computed(() => FAMILIES
  .map(entry => {
    const all = materials.value.filter(material => material.family === entry.family)
    return {
      ...entry,
      total: all.length,
      materials: onlyMissing.value ? all.filter(material => material.missing > 0) : all,
    }
  })
  .filter(entry => entry.total > 0))

// Tenue à jour par le store, comme pour l'overlay.
onMounted(() => { view.shoppingPageShown = true })
onBeforeUnmount(() => { view.shoppingPageShown = false })
</script>

<template>
  <section v-if="lines.length === 0 && crafts.length === 0" class="card empty">
    <strong>Wishlist vide</strong>
    <small>Clique sur un module dans « Vaisseaux », ou choisis une recette dans « Autres recettes ».</small>
  </section>

  <template v-else>
    <div class="toolbar">
      <div class="options">
        <button type="button" class="option" :class="{ active: view.unfiltered }" @click="view.showEverything()">Tout</button>
        <button
          v-for="ship in ships"
          :key="ship.shipId"
          type="button"
          class="option"
          :class="{ active: shipId === ship.shipId }"
          @click="view.shoppingFilter = { shipId: ship.shipId, buildId: null }"
        >
          {{ shipTypeLabel(ship.type) }}
        </button>
        <button
          v-for="build in builds"
          :key="`build-${build.id}`"
          type="button"
          class="option"
          :class="{ active: buildId === build.id }"
          @click="view.shoppingFilter = { shipId: null, buildId: build.id }"
        >
          Projet {{ build.name }}
        </button>
      </div>
      <div class="display">
        <label class="only-missing"><input v-model="onlyMissing" type="checkbox"> Manquants seulement</label>
        <button v-if="overlaySupported" type="button" class="overlay-button" :class="{ outline: !view.shoppingOverlayShown }" @click="toggleShoppingListOverlay">
          <i class="mdi mdi-picture-in-picture-top-right" aria-hidden="true" />
          {{ view.shoppingOverlayShown ? "Fermer l'overlay" : 'Overlay' }}
        </button>
      </div>
    </div>

    <div class="shopping" :aria-busy="shopping.list === null">
      <div v-if="shopping.list" class="column">
        <VisitsBlock v-if="shopping.engineerPlan" :plan="shopping.engineerPlan" :list="shopping.list" :lines="lines" :can-edit="canEdit" />

        <section class="card">
          <p class="summary">
            <span v-if="shopping.list.stockAt === null" class="warning">Stock jamais lu : lance le jeu avec Tools ouvert.</span>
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
                  <td class="name" :title="material.name">{{ displayName(material) }}</td>
                  <td>{{ material.owned }}</td>
                  <td>{{ material.needed }}</td>
                  <td v-if="material.missing" class="missing lacking">{{ material.missing }}</td>
                  <td v-else class="ready"><i class="mdi mdi-check" aria-label="Réuni" /></td>
                </tr>
              </tbody>
            </table>
          </div>
        </section>

        <TradesBlock v-if="shopping.list.stockAt !== null" :list="shopping.list" />
      </div>

      <WishlistBlock
        :lines="shownLines"
        :crafts="view.unfiltered ? crafts : []"
        :can-edit="canEdit"
        :shopping="shopping.list"
        :cards="shopping.engineerPlan?.engineers"
        @edit="emit('edit', $event)"
      />
    </div>
  </template>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

.toolbar { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: 0.5rem 1rem; }

.display { display: flex; flex-wrap: wrap; align-items: center; gap: 0.5rem 1rem; }
.overlay-button {
  width: auto;
  margin: 0;
  padding: 0.3rem 0.75rem;
  font-size: 0.8rem;

  &:not(.outline) { color: var(--pico-primary-inverse); }
}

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
  columns: 2 19rem;
  column-gap: 2rem;

  table + table { margin-top: 1.25rem; }
}

table {
  width: 100%;
  margin: 0;
  break-inside: avoid;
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
