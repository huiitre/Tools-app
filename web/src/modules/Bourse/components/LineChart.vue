<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref } from 'vue'
import type { Chart } from '../types/bourse.types'
import { formatDate, formatEuro } from '../utils/bourseFormat'

// Courbes en euros sur un seul axe : la somme versée en pointillés, puis une couleur fixe par série.
const props = defineProps<{ chart: Chart }>()

const HEIGHT = 280
const PAD = { top: 12, right: 16, bottom: 28, left: 72 }
const PALETTE_SIZE = 8

interface Line {
  key: string
  label: string
  dashed: boolean
  colorIndex: number
  values: (number | null)[]
}

// Livret A et LDDS ont les mêmes taux : leurs courbes identiques n'en font qu'une.
const lines = computed<Line[]>(() => {
  const result: Line[] = []
  const byValues = new Map<string, Line>()
  let colorIndex = 0
  for (const series of props.chart.series) {
    const signature = series.kind + JSON.stringify(series.values)
    const twin = byValues.get(signature)
    if (twin) {
      twin.label += ' / ' + series.label
      continue
    }
    const dashed = series.kind === 'invested'
    const line: Line = { key: series.key, label: series.label, dashed, colorIndex: dashed ? -1 : colorIndex++ % PALETTE_SIZE, values: series.values }
    byValues.set(signature, line)
    result.push(line)
  }
  return result
})

const hidden = ref<Set<string>>(new Set())
const visibleLines = computed(() => lines.value.filter(l => !hidden.value.has(l.key)))

function toggle(key: string) {
  const next = new Set(hidden.value)
  if (next.has(key)) next.delete(key)
  else next.add(key)
  hidden.value = next
}

const container = ref<HTMLElement | null>(null)
const width = ref(600)
let observer: ResizeObserver | null = null
onMounted(() => {
  observer = new ResizeObserver(entries => (width.value = Math.max(280, entries[0].contentRect.width)))
  if (container.value) observer.observe(container.value)
})
onBeforeUnmount(() => observer?.disconnect())

const yRange = computed(() => {
  const values = visibleLines.value.flatMap(l => l.values).filter((v): v is number => v !== null)
  if (values.length === 0) return { min: 0, max: 1 }
  const min = Math.min(...values)
  const max = Math.max(...values)
  const margin = (max - min) * 0.08 || max * 0.05 || 1
  return { min: Math.max(0, min - margin), max: max + margin }
})

const plotWidth = computed(() => width.value - PAD.left - PAD.right)
const plotHeight = HEIGHT - PAD.top - PAD.bottom
const count = computed(() => props.chart.dates.length)

const x = (index: number) => PAD.left + (count.value <= 1 ? 0 : (index / (count.value - 1)) * plotWidth.value)
const y = (value: number) => PAD.top + plotHeight - ((value - yRange.value.min) / (yRange.value.max - yRange.value.min)) * plotHeight

function path(values: (number | null)[]) {
  let d = ''
  let drawing = false
  values.forEach((value, index) => {
    if (value === null) {
      drawing = false
      return
    }
    d += `${drawing ? 'L' : 'M'}${x(index).toFixed(1)},${y(value).toFixed(1)}`
    drawing = true
  })
  return d
}

const yTicks = computed(() => {
  const { min, max } = yRange.value
  return Array.from({ length: 5 }, (_, i) => min + ((max - min) * i) / 4)
})

const xTicks = computed(() => {
  const n = count.value
  if (n === 0) return []
  const wanted = Math.max(2, Math.min(6, Math.floor(plotWidth.value / 110)))
  const step = Math.max(1, Math.round((n - 1) / (wanted - 1)))
  const ticks: number[] = []
  for (let i = 0; i < n; i += step) ticks.push(i)
  if (ticks[ticks.length - 1] !== n - 1) ticks[ticks.length - 1] = n - 1
  return ticks
})

const hoverIndex = ref<number | null>(null)

function onMove(event: MouseEvent) {
  const rect = (event.currentTarget as SVGElement).getBoundingClientRect()
  const relative = (event.clientX - rect.left - PAD.left) / plotWidth.value
  if (count.value === 0) return
  hoverIndex.value = Math.min(count.value - 1, Math.max(0, Math.round(relative * (count.value - 1))))
}

const tooltipLeft = computed(() => {
  if (hoverIndex.value === null) return 0
  const px = x(hoverIndex.value)
  return px > width.value / 2 ? px - 228 : px + 12
})

const hoverRows = computed(() => {
  const index = hoverIndex.value
  if (index === null) return []
  return visibleLines.value
    .map(l => ({ line: l, value: l.values[index] }))
    .filter(r => r.value !== null)
    .sort((a, b) => (b.value ?? 0) - (a.value ?? 0))
})

const showTable = ref(false)
const compactEuro = (value: number) =>
  value.toLocaleString('fr-FR', { style: 'currency', currency: 'EUR', maximumFractionDigits: 0 })
</script>

<template>
  <div class="line-chart">
    <div class="toolbar">
      <ul class="legend">
        <li v-for="l in lines" :key="l.key">
          <button type="button" :class="{ off: hidden.has(l.key) }" :aria-pressed="!hidden.has(l.key)" @click="toggle(l.key)">
            <span class="swatch" :class="[l.dashed ? 'dashed' : `c${l.colorIndex}`]" />
            {{ l.label }}
          </button>
        </li>
      </ul>
      <button type="button" class="table-toggle" @click="showTable = !showTable">
        <i :class="['mdi', showTable ? 'mdi-chart-line' : 'mdi-table']" aria-hidden="true" />
        {{ showTable ? 'Graphique' : 'Tableau' }}
      </button>
    </div>

    <div v-show="!showTable" ref="container" class="plot">
      <svg :width="width" :height="HEIGHT" role="img" aria-label="Évolution de la valeur dans le temps" @mousemove="onMove" @mouseleave="hoverIndex = null">
        <g class="grid">
          <line v-for="t in yTicks" :key="t" :x1="PAD.left" :x2="width - PAD.right" :y1="y(t)" :y2="y(t)" />
        </g>
        <g class="axis">
          <text v-for="t in yTicks" :key="'y' + t" :x="PAD.left - 8" :y="y(t) + 4" text-anchor="end">{{ compactEuro(t) }}</text>
          <text v-for="i in xTicks" :key="'x' + i" :x="x(i)" :y="HEIGHT - 8" text-anchor="middle">{{ formatDate(chart.dates[i]) }}</text>
        </g>
        <path
          v-for="l in visibleLines"
          :key="l.key"
          :d="path(l.values)"
          class="series"
          :class="[l.dashed ? 'dashed' : `c${l.colorIndex}`]"
        />
        <g v-if="hoverIndex !== null">
          <line class="crosshair" :x1="x(hoverIndex)" :x2="x(hoverIndex)" :y1="PAD.top" :y2="PAD.top + plotHeight" />
          <template v-for="r in hoverRows" :key="r.line.key">
            <circle :cx="x(hoverIndex)" :cy="y(r.value as number)" r="4" class="dot" :class="[r.line.dashed ? 'dashed' : `c${r.line.colorIndex}`]" />
          </template>
        </g>
      </svg>
      <div v-if="hoverIndex !== null && hoverRows.length" class="tooltip" :style="{ left: `${tooltipLeft}px` }">
        <strong>{{ formatDate(chart.dates[hoverIndex]) }}</strong>
        <div v-for="r in hoverRows" :key="r.line.key" class="tooltip-row">
          <span class="swatch" :class="[r.line.dashed ? 'dashed' : `c${r.line.colorIndex}`]" />
          <span class="name">{{ r.line.label }}</span>
          <span class="value">{{ formatEuro(r.value) }}</span>
        </div>
      </div>
    </div>

    <div v-if="showTable" class="table-wrap">
      <table>
        <thead>
          <tr>
            <th>Date</th>
            <th v-for="l in lines" :key="l.key">{{ l.label }}</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="(date, index) in chart.dates" :key="date">
            <td>{{ formatDate(date) }}</td>
            <td v-for="l in lines" :key="l.key">{{ formatEuro(l.values[index]) }}</td>
          </tr>
        </tbody>
      </table>
    </div>
  </div>
</template>

<style lang="scss" scoped>
.line-chart {
  --c0: #257de0; --c1: #f47230; --c2: #00b894; --c3: #f2a600;
  --c4: #ee7fac; --c5: #008a17; --c6: #6a4ce2; --c7: #ec4647;
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
}

:root[data-theme='dark'] .line-chart {
  --c0: #338ced; --c1: #e76624; --c2: #00a888; --c3: #d28e05;
  --c4: #e24d8b; --c5: #0aac23; --c6: #9887ef; --c7: #eb6263;
}

@for $i from 0 through 7 {
  .series.c#{$i} { stroke: var(--c#{$i}); }
  .swatch.c#{$i}, .dot.c#{$i} { background: var(--c#{$i}); fill: var(--c#{$i}); }
}

.toolbar {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  gap: 0.75rem;
}

.legend {
  display: flex;
  flex-wrap: wrap;
  gap: 0.25rem 0.75rem;
  margin: 0;
  padding: 0;

  li { list-style: none; margin: 0; }

  button {
    display: inline-flex;
    align-items: center;
    gap: 0.4rem;
    margin: 0;
    padding: 0.15rem 0.3rem;
    width: auto;
    background: transparent;
    border: 0;
    color: inherit;
    font-size: 0.8rem;

    &.off { opacity: 0.4; text-decoration: line-through; }
  }
}

.swatch {
  display: inline-block;
  width: 14px;
  height: 3px;
  border-radius: 2px;
  flex-shrink: 0;

  &.dashed {
    background: repeating-linear-gradient(90deg, var(--pico-muted-color) 0 4px, transparent 4px 7px);
  }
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

.plot {
  position: relative;
  width: 100%;
}

svg { display: block; overflow: visible; }

.grid line { stroke: var(--pico-muted-border-color); stroke-width: 1; }
.axis text { fill: var(--pico-muted-color); font-size: 11px; }

.series {
  fill: none;
  stroke-width: 2;
  stroke-linejoin: round;
  stroke-linecap: round;

  &.dashed { stroke: var(--pico-muted-color); stroke-dasharray: 5 4; }
}

.crosshair { stroke: var(--pico-muted-color); stroke-width: 1; stroke-dasharray: 2 3; }

.dot {
  stroke: var(--pico-card-background-color);
  stroke-width: 2;
  &.dashed { fill: var(--pico-muted-color); }
}

.tooltip {
  position: absolute;
  top: 8px;
  width: 216px;
  pointer-events: none;
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-muted-border-color);
  border-radius: var(--pico-border-radius);
  box-shadow: var(--pico-card-box-shadow);
  padding: 0.5rem 0.6rem;
  font-size: 0.78rem;
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
}

.tooltip-row {
  display: flex;
  align-items: center;
  gap: 0.4rem;
  .name { flex: 1; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
  .value { font-variant-numeric: tabular-nums; }
}

.table-wrap {
  max-height: 320px;
  overflow: auto;

  table { width: 100%; font-size: 0.8rem; margin: 0; border-collapse: collapse; }
  td, th {
    padding: 0.35rem 0.6rem;
    line-height: 1.35;
    text-align: right;
    white-space: nowrap;
    font-variant-numeric: tabular-nums;
    border-bottom: 1px solid var(--pico-muted-border-color);
  }
  th { font-size: 0.75rem; font-weight: 500; color: var(--pico-muted-color); }
  td:first-child, th:first-child { text-align: left; }
}
</style>
