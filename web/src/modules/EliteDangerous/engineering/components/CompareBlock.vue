<script setup lang="ts">
import { computed, reactive, ref, watch } from 'vue'
import { useCommanderStore } from '@/modules/EliteDangerous/commander/store/commander.store'
import { displayName } from '@/modules/EliteDangerous/shared/utils/displayName'
import { useFleetStore } from '@/modules/EliteDangerous/ship/store/fleet.store'
import { shipTypeLabel } from '@/modules/EliteDangerous/ship/utils/shipNames'
import { useStatisticDetails } from '../composables/useStatisticDetails'
import { evaluateBuild, fetchFleetShip, fetchStockShip } from '../fetch/outfitting.fetch'
import { useShipBuildsStore } from '../store/shipBuilds.store'
import { MAX_COMPARED, sameShip, useShipComparisonStore, type ComparedShip } from '../store/shipComparison.store'
import type { BuildSheet } from '../types/outfitting.types'
import { useEngineeringPlanStore } from '../store/engineeringPlan.store'
import { improvementLabel, MODULE_GROUPS, slotLabel } from '../utils/engineeringLabels'
import { comparedSlots, moduleVariant, ownedShipLabel } from '../utils/shipBuild'
import { comparisonGroups } from '../utils/shipStatistics'
import ComparePicker, { type CompareChoice } from './ComparePicker.vue'
import GradeLevel from './GradeLevel.vue'

// Vaisseaux possédés, projets et vaisseaux d'usine côte à côte ; le premier sert de référence aux écarts.

// version : change quand l'équipement change, la fiche est alors relue.
interface Candidate extends CompareChoice {
  version: string
  read: () => Promise<{ data: BuildSheet }>
}

const DIFFERENCES_KEY = 'elite.engineering.differencesOnly'

const comparison = useShipComparisonStore()
const plan = useEngineeringPlanStore()
const commander = useCommanderStore()
const fleet = useFleetStore()
const shipBuilds = useShipBuildsStore()
const { open, toggle } = useStatisticDetails()
const differencesOnly = ref(localStorage.getItem(DIFFERENCES_KEY) === 'true')
watch(differencesOnly, value => localStorage.setItem(DIFFERENCES_KEY, String(value)))

const candidates = computed<Candidate[]>(() => [
  ...fleet.ships.filter(ship => ship.modules !== null).map((ship): Candidate => ({
    ship: { kind: 'fleet', id: String(ship.shipId) },
    label: ownedShipLabel(ship),
    detail: ship.name ? `Mon vaisseau · ${ship.name}` : 'Mon vaisseau',
    version: ship.at,
    read: () => fetchFleetShip(commander.shownFid!, ship.shipId),
  })),
  ...shipBuilds.builds.map((build): Candidate => ({
    ship: { kind: 'builds', id: String(build.id) },
    label: build.name,
    detail: `Projet · ${shipTypeLabel(build.ship)}`,
    version: build.updatedAt,
    read: () => evaluateBuild(build.ship, build.modules),
  })),
  ...shipBuilds.offers.filter(offer => offer.known).map((offer): Candidate => ({
    ship: { kind: 'game', id: offer.symbol },
    label: shipTypeLabel(offer.symbol),
    detail: 'D\'usine',
    version: '',
    read: () => fetchStockShip(offer.symbol),
  })),
].sort((a, b) => a.label.localeCompare(b.label, 'fr')))

const keyOf = ({ ship, version }: Candidate) => `${ship.kind}-${ship.id}-${version}`

// Un vaisseau vendu entre-temps disparaît.
const chosen = computed(() => comparison.ships.flatMap(ship => candidates.value.find(candidate => sameShip(candidate.ship, ship)) ?? []))
const choices = computed(() => candidates.value.filter(candidate => !chosen.value.includes(candidate)))

const sheets = reactive(new Map<string, BuildSheet>())
const failed = reactive(new Set<string>())

async function load(candidate: Candidate) {
  const key = keyOf(candidate)
  failed.delete(key)
  try {
    const { data } = await candidate.read()
    sheets.set(key, data)
  } catch (e) {
    failed.add(key)
    console.warn('[EliteEngineering] Fiche à comparer indisponible', e)
  }
}

watch(() => chosen.value.map(keyOf).join(), () => {
  for (const candidate of chosen.value) if (!sheets.has(keyOf(candidate))) void load(candidate)
}, { immediate: true })

// Vaisseaux dont la fiche est lue ; la colonne des autres attend.
const ready = computed(() => chosen.value.filter(candidate => sheets.has(keyOf(candidate))))
const readySheets = computed(() => ready.value.map(candidate => sheets.get(keyOf(candidate))!))
const comparing = computed(() => ready.value.length > 1)

const allGroups = computed(() => comparisonGroups(readySheets.value.map(sheet => sheet.statistics)))
const hidesSame = computed(() => differencesOnly.value && comparing.value)
const groups = computed(() => allGroups.value
  .map(group => ({ ...group, rows: group.rows.filter(row => (open.value || !row.detail) && !(hidesSame.value && row.same)) }))
  .filter(group => group.rows.length > 0))
const hiddenDifferences = computed(() => open.value ? 0 : allGroups.value.flatMap(group => group.rows).filter(row => row.detail && !row.same).length)

const sameModel = computed(() => comparing.value && readySheets.value.every(sheet => sheet.ship === readySheets.value[0].ship))
const moduleGroups = computed(() => sameModel.value
  ? MODULE_GROUPS
    .map(group => ({ ...group, rows: comparedSlots(readySheets.value, group.category).filter(row => !(hidesSame.value && row.same)) }))
    .filter(group => group.rows.length > 0)
  : [])

// null : fenêtre fermée ; replaced null : nouveau vaisseau.
const picking = ref<{ replaced: ComparedShip | null } | null>(null)

function pick(ship: ComparedShip) {
  if (picking.value?.replaced) comparison.replace(picking.value.replaced, ship)
  else comparison.add(ship)
  picking.value = null
}
</script>

<template>
  <section class="card compare">
    <div class="tools">
      <h5>{{ comparing ? `Écarts avec ${ready[0].label}` : 'Choisis deux ou trois vaisseaux' }}</h5>
      <template v-if="ready.length">
        <label v-if="comparing"><input v-model="differencesOnly" type="checkbox"> Différences seulement</label>
        <button type="button" class="option" :class="{ active: open }" :aria-expanded="open" title="Résistances et dégâts par type" @click="toggle">
          Détails<template v-if="comparing && hiddenDifferences"> · {{ hiddenDifferences }} différence{{ hiddenDifferences > 1 ? 's' : '' }}</template>
        </button>
      </template>
    </div>

    <div class="scroll">
      <table>
        <thead>
          <tr>
            <td />
            <th v-for="candidate in chosen" :key="keyOf(candidate)" scope="col">
              <div class="chosen">
                <button type="button" class="pick" title="Changer de vaisseau" @click="picking = { replaced: candidate.ship }">
                  <span>{{ candidate.label }}</span>
                  <small>{{ candidate.detail }}</small>
                </button>
                <button type="button" class="icon-button" :title="`Retirer ${candidate.label}`" @click="comparison.remove(candidate.ship)">
                  <i class="mdi mdi-close" aria-hidden="true" />
                </button>
              </div>
              <button v-if="failed.has(keyOf(candidate))" type="button" class="option lacking" @click="load(candidate)">Fiche indisponible, réessayer</button>
            </th>
            <td v-if="chosen.length < MAX_COMPARED" class="adding">
              <button type="button" class="option" @click="picking = { replaced: null }"><i class="mdi mdi-plus" aria-hidden="true" /> Ajouter un vaisseau</button>
            </td>
          </tr>
        </thead>

        <tbody v-for="group in ready.length ? groups : []" :key="group.title">
          <tr class="title"><th :colspan="chosen.length + 1" scope="rowgroup"><span><i class="mdi" :class="group.icon" aria-hidden="true" /> {{ group.title }}</span></th></tr>
          <tr v-for="row in group.rows" :key="row.label">
            <th scope="row">{{ row.label }}</th>
            <td v-for="candidate in chosen" :key="keyOf(candidate)">
              <template v-for="cell in [row.values[ready.indexOf(candidate)]]">
                <template v-if="cell">
                  <span :class="{ ready: cell.best, lacking: cell.alert }">{{ cell.value }}</span>
                  <span v-if="cell.change" class="change" :class="cell.change.better ? 'ready' : 'worse'">{{ cell.change.text }}</span>
                </template>
              </template>
            </td>
          </tr>
        </tbody>

        <tbody v-for="group in moduleGroups" :key="group.category">
          <tr class="title"><th :colspan="chosen.length + 1" scope="rowgroup"><span><i class="mdi" :class="group.icon" aria-hidden="true" /> {{ group.label }}</span></th></tr>
          <tr v-for="row in group.rows" :key="row.slot" :class="{ same: row.same }">
            <th scope="row">{{ slotLabel(row.slot, row.size) }}</th>
            <td v-for="candidate in chosen" :key="keyOf(candidate)">
              <template v-for="module in [row.modules[ready.indexOf(candidate)]]">
                <template v-if="module">
                  <span :title="module.name">{{ displayName(module) }} <small>{{ moduleVariant(module) }}</small></span>
                  <div v-if="module.engineering?.blueprint || module.engineering?.experimental" class="engineering">
                    <span v-if="module.engineering.blueprint" :title="module.engineering.blueprint">{{ improvementLabel(plan.blueprints, module.target, module.engineering.blueprint) }}</span>
                    <GradeLevel v-if="module.engineering.blueprint" :level="module.engineering.grade" :quality="1" />
                    <span v-if="module.engineering.experimental" class="experimental" :title="module.engineering.experimental">+ {{ improvementLabel(plan.blueprints, module.target, module.engineering.experimental) }}</span>
                  </div>
                </template>
                <span v-else-if="module === null" class="vacant">Vide</span>
              </template>
            </td>
          </tr>
        </tbody>
      </table>
    </div>
    <p v-if="hidesSame && !groups.length && !moduleGroups.length" class="note">Aucune différence.</p>
    <p v-if="comparing && !sameModel" class="note">Modèles différents : leurs emplacements ne correspondent pas, les modules ne sont pas comparés.</p>

    <ComparePicker v-if="picking" :choices="choices" @pick="pick" @close="picking = null" />
  </section>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

.compare { grid-column: 1 / -1; }

.tools {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.4rem 1rem;
  margin-bottom: 0.4rem;

  h5 { margin: 0 auto 0 0; }
  label { display: flex; align-items: center; margin: 0; font-size: 0.78rem; }
  input { width: 1rem; height: 1rem; margin: 0 0.4rem 0 0; }
}

.scroll { overflow-x: auto; }

table { width: 100%; margin: 0; font-size: 0.8rem; table-layout: fixed; border-collapse: collapse; }

th, td {
  padding: 0.2rem 0.5rem;
  color: inherit;
  font-size: inherit;
  font-weight: 400;
  text-align: left;
  vertical-align: baseline;
  background: none;
  border: none;
  overflow-wrap: anywhere;
}

tbody tr:not(.title) > * { border-top: 1px solid var(--pico-muted-border-color); }
tbody tr:not(.title):hover > * { background: color-mix(in srgb, var(--pico-muted-color) 10%, var(--pico-card-background-color)); }

// Noms des lignes toujours visibles quand le tableau défile sur le côté.
tr > :first-child:not([colspan]) {
  position: sticky;
  left: 0;
  z-index: 1;
  width: 14rem;
  color: var(--pico-muted-color);
  background: var(--pico-card-background-color);
}

.title th {
  padding-top: 0.8rem;
  font-size: 0.85rem;
  font-weight: 600;

  span { position: sticky; left: 0.5rem; }
  .mdi { color: var(--pico-primary); }
}

td { font-variant-numeric: tabular-nums; }
.change { margin-left: 0.5rem; font-weight: 600; }
.same td { opacity: 0.55; }
.vacant { color: var(--pico-muted-color); opacity: 0.7; }
.engineering { font-size: 0.75rem; }
.engineering .level { margin: 0 0.3rem; }

.chosen { display: flex; align-items: flex-start; gap: 0.3rem; }

.pick {
  display: flex;
  flex: 0 1 auto;
  flex-direction: column;
  width: auto;
  margin: 0;
  padding: 0;
  color: inherit;
  font-size: 0.88rem;
  font-weight: 600;
  line-height: 1.3;
  text-align: left;
  background: none;
  border: none;
  box-shadow: none;

  small { color: var(--pico-muted-color); font-size: 0.72rem; font-weight: 400; }
  &:hover span { text-decoration: underline; }
}

.note { margin: 0.8rem 0 0; color: var(--pico-muted-color); font-size: 0.78rem; }

@media (max-width: 760px) {
  th, td { padding-inline: 0.3rem; }
  tr > :first-child:not([colspan]) { width: 5.8rem; }
  thead th { width: 6.6rem; }
  .adding { width: 7rem; }
  .change { display: block; margin: 0; }
}
</style>
