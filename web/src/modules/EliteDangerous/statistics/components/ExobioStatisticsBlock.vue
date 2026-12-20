<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import TimeSeriesChart from '@/components/charts/TimeSeriesChart.vue'
import type { ChartPanel, ChartSeries, ChartWindow } from '@/components/charts/timeSeriesChart.types'
import { fetchExobioHistory } from '../fetch/statistics.fetch'
import type { ExobioBucketSize, ExobioHistory } from '../types/statistics.types'
import { bucketPoints, bucketSizeFor, DAY, deathPoints, fullWindow, HOUR, sampledPoints, samplePayout, scanPoints, soldPoints, windowTotals } from '../utils/exobioStats'
import { formatCredits, formatCreditsAxis } from '@/modules/EliteDangerous/exobiology/utils/formatCredits'

// Premier jour d'Elite Dangerous : borne basse de « tout l'historique ».
const GAME_RELEASE = new Date(Date.UTC(2014, 11, 16))

const PRESETS: { key: string; label: string; span: number | null }[] = [
  { key: '24h', label: '24 h', span: DAY },
  { key: '7d', label: '7 j', span: 7 * DAY },
  { key: '30d', label: '30 j', span: 30 * DAY },
  { key: '1y', label: '1 an', span: 365 * DAY },
  { key: 'all', label: 'Tout', span: null },
]

const BUCKET_LABEL: Record<ExobioBucketSize, string> = { hour: 'Prélevé par heure', day: 'Prélevé par jour', month: 'Prélevé par mois' }

const history = ref<ExobioHistory | null>(null)
const error = ref<string | null>(null)
const showScans = ref(false)
const window = ref<ChartWindow>({ start: Date.now() - 30 * DAY, end: Date.now() })
const activePreset = ref<string | null>('30d')

onMounted(async () => {
  try {
    const { data } = await fetchExobioHistory(GAME_RELEASE, new Date(Date.now() + DAY))
    history.value = data
  } catch {
    error.value = 'Statistiques indisponibles pour le moment.'
  }
})

function selectPreset(key: string) {
  const preset = PRESETS.find(item => item.key === key)
  if (!preset || !history.value) return
  const now = Date.now()
  window.value = preset.span === null ? fullWindow(history.value, now) : { start: now - preset.span, end: now }
  activePreset.value = key
}

// Zoom fait dans le graphique : plus aucun préréglage n'est actif.
function onWindow(next: ChartWindow) {
  window.value = next
  activePreset.value = null
}

const bucketSize = computed(() => bucketSizeFor(window.value))

const panels = computed<ChartPanel[]>(() => [
  { label: 'Cumul', weight: 3 },
  { label: BUCKET_LABEL[bucketSize.value], weight: 2, zeroBased: true },
])

const sampled = computed(() => (history.value ? sampledPoints(history.value.samples) : []))

const series = computed<ChartSeries[]>(() => {
  if (!history.value) return []
  const result: ChartSeries[] = [
    { key: 'sampled', label: 'Prélevé (attendu)', kind: 'step', color: 0, panel: 0, points: sampled.value, symbolSize: 6 },
    { key: 'sold', label: 'Vendu (réel)', kind: 'step', color: 1, panel: 0, points: soldPoints(history.value.sales), symbolSize: 9 },
    { key: 'deaths', label: 'Mort', kind: 'points', color: 'muted', panel: 0, points: deathPoints(history.value.deaths, sampled.value), symbolSize: 12, symbol: 'triangle' },
    { key: 'buckets', label: BUCKET_LABEL[bucketSize.value], kind: 'bars', color: 0, panel: 1, points: bucketPoints(history.value.samples, bucketSize.value) },
  ]
  if (showScans.value) {
    result.splice(1, 0, { key: 'scans', label: 'Log et Sample', kind: 'points', color: 'muted', panel: 0, points: scanPoints(history.value.samples, sampled.value), symbolSize: 5 })
  }
  return result
})

const totals = computed(() => (history.value ? windowTotals(history.value, window.value) : null))

const tiles = computed(() => {
  const t = totals.value
  if (!t) return []
  const plural = (count: number, word: string) => `${count} ${word}${count > 1 ? 's' : ''}`
  return [
    { label: 'Prélevé (attendu)', icon: 'mdi-sprout', amount: t.sampled, detail: plural(t.analyses, 'analyse') },
    { label: 'Vendu (réel)', icon: 'mdi-cash-multiple', amount: t.sold, detail: plural(t.sales, 'vente') },
    { label: 'Par heure active', icon: 'mdi-clock-outline', amount: t.activeHours ? Math.round(t.sampled / t.activeHours) : 0, detail: plural(t.activeHours, 'heure') },
    { label: 'Par jour joué', icon: 'mdi-calendar-check', amount: t.activeDays ? Math.round(t.sampled / t.activeDays) : 0, detail: plural(t.activeDays, 'jour') },
    { label: 'Perdu à la mort', icon: 'mdi-skull-outline', amount: t.lost, detail: plural(t.deaths, 'mort') },
  ]
})

// Prélèvements de la fenêtre, les plus récents d'abord.
const rows = computed(() => {
  if (!history.value) return []
  return history.value.samples
    .filter(sample => showScans.value || sample.scanType === 'Analyse')
    .filter(sample => {
      const time = new Date(sample.sampledAt).getTime()
      return time >= window.value.start && time <= window.value.end
    })
    .slice()
    .reverse()
})

const periodLabel = computed(() => {
  const format = (time: number) => new Date(time).toLocaleString('fr-FR', { day: 'numeric', month: 'short', year: 'numeric', ...(window.value.end - window.value.start <= 3 * DAY ? { hour: '2-digit', minute: '2-digit' } : {}) })
  return `${format(window.value.start)} → ${format(window.value.end)}`
})

const sampleTime = (iso: string) => new Date(iso).toLocaleString('fr-FR', { day: '2-digit', month: '2-digit', year: '2-digit', hour: '2-digit', minute: '2-digit' })
const showTable = ref(false)
const hasData = computed(() => !!history.value && (history.value.samples.length > 0 || history.value.sales.length > 0))
// Pas de zoom plus fin qu'une heure : en dessous, les barres n'ont plus de sens.
const minSpanReached = computed(() => window.value.end - window.value.start < HOUR)
</script>

<template>
  <section class="card exobio-block">
    <header class="block-header">
      <h3><i class="mdi mdi-sprout" aria-hidden="true" /> Exobiologie</h3>
      <div class="presets" role="group" aria-label="Période">
        <button
          v-for="preset in PRESETS"
          :key="preset.key"
          type="button"
          :class="{ active: activePreset === preset.key }"
          :aria-pressed="activePreset === preset.key"
          :disabled="!history"
          @click="selectPreset(preset.key)"
        >
          {{ preset.label }}
        </button>
      </div>
    </header>

    <p v-if="error" class="message">{{ error }}</p>
    <p v-else-if="!history" class="message" aria-busy="true">Chargement…</p>
    <div v-else-if="!hasData" class="empty">
      <i class="mdi mdi-sprout-outline" aria-hidden="true" />
      Aucun prélèvement enregistré pour l'instant : Tools (Electron) les envoie depuis le journal du jeu.
    </div>

    <template v-else>
      <div class="period">
        <span>{{ periodLabel }}</span>
        <small>Molette ou glisser pour zoomer, curseur du bas pour se déplacer.</small>
      </div>

      <div class="tiles">
        <div v-for="tile in tiles" :key="tile.label" class="tile">
          <span class="stat-label"><i :class="['mdi', tile.icon]" aria-hidden="true" /> {{ tile.label }}</span>
          <span class="value"><strong class="amount">{{ formatCredits(tile.amount) }}</strong><span class="count">{{ tile.detail }}</span></span>
        </div>
      </div>

      <div class="chart-toolbar">
        <label class="scans-toggle">
          <input v-model="showScans" type="checkbox" role="switch" />
          Afficher les Log et Sample
        </label>
        <button type="button" class="table-toggle" @click="showTable = !showTable">
          <i :class="['mdi', showTable ? 'mdi-chart-line' : 'mdi-table']" aria-hidden="true" />
          {{ showTable ? 'Graphique' : 'Tableau' }}
        </button>
      </div>

      <TimeSeriesChart
        v-show="!showTable"
        :panels="panels"
        :series="series"
        :format-axis="formatCreditsAxis"
        :window="window"
        :height="460"
        @update:window="onWindow"
      />
      <small v-if="minSpanReached && !showTable" class="message">Zoom maximal : moins d'une heure visible.</small>

      <div v-if="showTable" class="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Date</th>
              <th>Type</th>
              <th>Espèce</th>
              <th>Système</th>
              <th>Planète</th>
              <th class="amount-col">Montant</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="row in rows" :key="row.sampledAt + row.scanType + row.speciesName + row.bodyName">
              <td>{{ sampleTime(row.sampledAt) }}</td>
              <td>{{ row.scanType }}</td>
              <td>{{ row.variantName || row.speciesName }}</td>
              <td>{{ row.systemName ?? '—' }}</td>
              <td>{{ row.bodyName ?? '—' }}</td>
              <td class="amount-col">
                <template v-if="row.scanType === 'Analyse'">{{ formatCredits(samplePayout(row)) }}<span v-if="row.bonusExpected" class="bonus">×5</span></template>
                <template v-else>—</template>
              </td>
            </tr>
          </tbody>
        </table>
        <p v-if="rows.length === 0" class="message">Aucun prélèvement sur cette période.</p>
      </div>
    </template>
  </section>
</template>

<style lang="scss" scoped>
.card {
  padding: 1rem 1.1rem;
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-card-border-color);
  border-radius: var(--pico-border-radius);
}

.exobio-block {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
}

.block-header {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;

  h3 { margin: 0; font-size: 1.05rem; }
}

.presets {
  display: inline-flex;
  width: auto;
  border: 1px solid var(--pico-muted-border-color);
  border-radius: var(--pico-border-radius);
  overflow: hidden;

  button {
    flex: 0 0 auto;
    margin: 0;
    width: auto;
    padding: 0.25rem 0.7rem;
    font-size: 0.8rem;
    background: transparent;
    border: 0;
    border-radius: 0;
    color: inherit;

    & + button { border-left: 1px solid var(--pico-muted-border-color); }

    &.active {
      background: var(--pico-primary-background);
      color: var(--pico-primary-inverse);
    }
  }
}

.period {
  display: flex;
  flex-wrap: wrap;
  align-items: baseline;
  gap: 0.25rem 0.75rem;
  font-size: 0.85rem;

  small { color: var(--pico-muted-color); font-size: 0.75rem; }
}

.tiles {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(11rem, 1fr));
  gap: 0.5rem;
}

.tile {
  display: flex;
  flex-direction: column;
  gap: 0.15rem;
  padding: 0.5rem 0.8rem;
  border: 1px solid var(--pico-muted-border-color);
  border-radius: var(--pico-border-radius);

  .value { display: flex; align-items: baseline; gap: 0.5rem; flex-wrap: wrap; }
  .amount { font-size: 1.1rem; font-variant-numeric: tabular-nums; }
  .count { color: var(--pico-muted-color); font-size: 0.75rem; }
}

.stat-label {
  color: var(--pico-muted-color);
  font-size: 0.78rem;
}

.chart-toolbar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
}

.scans-toggle {
  display: inline-flex;
  align-items: center;
  gap: 0.4rem;
  margin: 0;
  font-size: 0.82rem;

  input { margin: 0; }
}

.table-toggle {
  margin: 0;
  width: auto;
  padding: 0.2rem 0.6rem;
  font-size: 0.8rem;
  background: transparent;
  border: 1px solid var(--pico-muted-border-color);
  color: inherit;
  white-space: nowrap;
}

.table-wrap {
  max-height: 460px;
  overflow: auto;

  table { width: 100%; font-size: 0.8rem; margin: 0; border-collapse: collapse; }
  td, th {
    padding: 0.35rem 0.6rem;
    line-height: 1.35;
    text-align: left;
    white-space: nowrap;
    border-bottom: 1px solid var(--pico-muted-border-color);
  }
  th { position: sticky; top: 0; background: var(--pico-card-background-color); font-size: 0.75rem; font-weight: 500; color: var(--pico-muted-color); }
  .amount-col { text-align: right; font-variant-numeric: tabular-nums; }
  .bonus { margin-left: 0.35rem; color: var(--pico-muted-color); font-size: 0.7rem; }
}

.empty {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 0.5rem;
  padding: 2rem 0;
  color: var(--pico-muted-color);
}

.message {
  margin: 0;
  color: var(--pico-muted-color);
  font-size: 0.8rem;
}
</style>
