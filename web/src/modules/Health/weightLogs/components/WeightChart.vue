<script setup lang="ts">
import { computed, ref } from 'vue'
import TimeSeriesChart from '@/components/charts/TimeSeriesChart.vue'
import type { ChartPanel, ChartSeries, ChartWindow } from '@/components/charts/timeSeriesChart.types'
import type { WeightLog } from '../types/weightLogs.types'
import { DAY } from '../../shared/utils/dates'
import { formatLogDate, formatMeasure, movingAverage } from '../utils/weightLogs.utils'

const props = defineProps<{ weightLogs: WeightLog[] }>()

const PERIOD_KEY = 'health.chartPeriod'

const PERIODS: { key: string; label: string; span: number | null }[] = [
  { key: '1m', label: '1 mois', span: 30 * DAY },
  { key: '3m', label: '3 mois', span: 91 * DAY },
  { key: '1y', label: '1 an', span: 365 * DAY },
  { key: 'all', label: 'Tout', span: null },
]

const savedPeriod = localStorage.getItem(PERIOD_KEY)
const period = ref<string | null>(PERIODS.some(item => item.key === savedPeriod) ? savedPeriod : 'all')
// Fenêtre choisie en zoomant dans le graphique ; elle remplace alors la période.
const zoom = ref<ChartWindow | null>(null)

const timeOf = (weightLog: WeightLog) => new Date(weightLog.logDate).getTime()

const chartWindow = computed<ChartWindow>(() => {
  if (zoom.value) return zoom.value
  const now = Date.now()
  const span = PERIODS.find(item => item.key === period.value)?.span
  if (span) return { start: now - span, end: now }
  const times = props.weightLogs.map(timeOf)
  return { start: Math.min(...times) - DAY, end: Math.max(...times) + DAY }
})

const waistLogs = computed(() => props.weightLogs.filter(weightLog => weightLog.waistCm !== null))

const panels = computed<ChartPanel[]>(() => [
  { label: 'Poids (kg)', weight: 3 },
  ...(waistLogs.value.length ? [{ label: 'Tour de taille (cm)', weight: 1 }] : []),
])

const series = computed<ChartSeries[]>(() => {
  const chronological = [...props.weightLogs].reverse()
  const result: ChartSeries[] = [
    {
      key: 'weight', label: 'Pesées', kind: 'points', color: 'muted', panel: 0, symbolSize: 7,
      points: chronological.map(weightLog => ({ time: timeOf(weightLog), value: weightLog.weight, details: [`${formatMeasure(weightLog.weight)} kg`, formatLogDate(weightLog.logDate)] })),
    },
    {
      key: 'average', label: 'Moyenne sur 7 jours', kind: 'line', color: 0, panel: 0,
      points: movingAverage(props.weightLogs).map(point => ({ ...point, details: [`${formatMeasure(point.value)} kg en moyenne`, formatLogDate(new Date(point.time).toISOString())] })),
    },
  ]
  if (waistLogs.value.length) {
    result.push({
      key: 'waist', label: 'Tour de taille', kind: 'line', color: 1, panel: 1, symbolSize: 7,
      points: chronological.flatMap(weightLog => (weightLog.waistCm === null ? [] : [{ time: timeOf(weightLog), value: weightLog.waistCm, details: [`${formatMeasure(weightLog.waistCm)} cm`, formatLogDate(weightLog.logDate)] }])),
    })
  }
  return result
})

const isEmpty = computed(() => !props.weightLogs.some(weightLog => timeOf(weightLog) >= chartWindow.value.start && timeOf(weightLog) <= chartWindow.value.end))

function selectPeriod(key: string) {
  period.value = key
  zoom.value = null
  localStorage.setItem(PERIOD_KEY, key)
}
</script>

<template>
  <div class="weight-chart">
    <div class="periods" role="group" aria-label="Période">
      <button
        v-for="item in PERIODS"
        :key="item.key"
        type="button"
        :class="{ active: !zoom && period === item.key }"
        :aria-pressed="!zoom && period === item.key"
        @click="selectPeriod(item.key)"
      >
        {{ item.label }}
      </button>
    </div>
    <p v-if="isEmpty">Aucune pesée sur cette période.</p>
    <TimeSeriesChart :panels="panels" :series="series" :format-axis="formatMeasure" :window="chartWindow" @update:window="zoom = $event" />
  </div>
</template>

<style lang="scss" scoped>
.weight-chart {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;

  p { margin: 0; color: var(--pico-muted-color); font-size: 0.875rem; }
}

.periods {
  display: flex;
  align-self: flex-start;
  width: auto;
  gap: 0.25rem;

  button {
    flex: none;
    margin: 0;
    width: auto;
    padding: 0.35rem 0.75rem;
    background: transparent;
    border: 0;
    color: var(--pico-muted-color);
    font-size: 0.875rem;

    &.active { color: var(--pico-primary); font-weight: 600; }
  }
}
</style>
