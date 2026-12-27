<script setup lang="ts">
import { onBeforeUnmount, onMounted, ref, watch } from 'vue'
import * as echarts from 'echarts/core'
import { BarChart, LineChart, ScatterChart } from 'echarts/charts'
import { DataZoomComponent, GridComponent, LegendComponent, TooltipComponent } from 'echarts/components'
import { CanvasRenderer } from 'echarts/renderers'
import langFR from 'echarts/i18n/langFR-obj.js'
import type { ChartPanel, ChartSeries, ChartSeriesColor, ChartWindow } from './timeSeriesChart.types'

// Graphique temporel générique, seul fichier à connaître ECharts : panneaux superposés (un axe vertical chacun) qui
// partagent l'axe du temps et le zoom (molette, glisser, curseur du bas). Le parent décrit les séries
// (timeSeriesChart.types.ts) et reçoit la fenêtre visible par v-model:window.
echarts.use([LineChart, BarChart, ScatterChart, GridComponent, TooltipComponent, DataZoomComponent, LegendComponent, CanvasRenderer])
echarts.registerLocale('FR', langFR)

const props = defineProps<{
  panels: ChartPanel[]
  series: ChartSeries[]
  // Valeur dans l'infobulle et sur l'axe vertical.
  formatAxis: (value: number) => string
  window: ChartWindow | null
  height?: number
}>()

const emit = defineEmits<{ (e: 'update:window', window: ChartWindow): void }>()

const LEGEND_HEIGHT = 32
const BOTTOM = 72
const PANEL_GAP = 28

const root = ref<HTMLElement | null>(null)
const host = ref<HTMLElement | null>(null)
let chart: echarts.ECharts | null = null
let lastWindow: ChartWindow | null = null
// Vrai pendant un zoom demandé par le parent : ECharts le renvoie en « datazoom », il ne doit pas lui revenir.
let applying = false

const css = (name: string) => (root.value ? getComputedStyle(root.value).getPropertyValue(name).trim() : '')
const colorOf = (color: ChartSeriesColor) => (color === 'muted' ? css('--pico-muted-color') : css(`--c${color}`))

const escapeHtml = (text: string) =>
  text.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;')

function buildOption() {
  const totalHeight = props.height ?? 420
  const available = totalHeight - LEGEND_HEIGHT - BOTTOM - PANEL_GAP * (props.panels.length - 1)
  const weights = props.panels.reduce((total, panel) => total + panel.weight, 0) || 1
  let top = LEGEND_HEIGHT
  const grids = props.panels.map(panel => {
    const height = (available * panel.weight) / weights
    const grid = { top, height, left: 64, right: 20 }
    top += height + PANEL_GAP
    return grid
  })
  const muted = css('--pico-muted-color')
  const border = css('--pico-muted-border-color')
  const text = css('--pico-color')
  const surface = css('--pico-card-background-color')
  const allAxes = props.panels.map((_, index) => index)
  const last = props.panels.length - 1

  return {
    animation: false,
    textStyle: { fontFamily: 'inherit' },
    legend: {
      top: 0,
      right: 0,
      icon: 'roundRect',
      itemWidth: 14,
      itemHeight: 4,
      textStyle: { color: text, fontSize: 12 },
      inactiveColor: border,
    },
    tooltip: {
      trigger: 'item',
      confine: true,
      backgroundColor: surface,
      borderColor: border,
      textStyle: { color: text, fontSize: 12 },
      // Le HTML de l'infobulle hérite sinon de la taille de police de la page.
      extraCssText: 'font-size: 12px; line-height: 1.45; max-width: 320px; white-space: normal;',
      formatter: (params: { data: { details?: string[] } }) => {
        const [first, ...rest] = params.data.details ?? []
        return [`<strong>${escapeHtml(first ?? '')}</strong>`, ...rest.map(escapeHtml)].join('<br>')
      },
    },
    grid: grids,
    xAxis: props.panels.map((_, index) => ({
      type: 'time',
      gridIndex: index,
      axisLine: { lineStyle: { color: border } },
      axisTick: { show: false },
      axisLabel: { show: index === last, color: muted, fontSize: 11, hideOverlap: true },
      splitLine: { show: false },
    })),
    yAxis: props.panels.map((panel, index) => ({
      type: 'value',
      gridIndex: index,
      name: panel.label,
      nameTextStyle: { color: muted, fontSize: 11, align: 'left', padding: [0, 0, 0, -56] },
      // Barres partent de zéro ; une courbe cumulée se cale sur la fenêtre visible.
      min: panel.zeroBased ? 0 : undefined,
      splitNumber: 3,
      // Bornes calculées (fitAxes) : pas de graduation à leur valeur exacte, peu lisible.
      axisLabel: { color: muted, fontSize: 11, showMinLabel: !!panel.zeroBased, showMaxLabel: false, formatter: (value: number) => props.formatAxis(value) },
      splitLine: { lineStyle: { color: border } },
    })),
    dataZoom: [
      { type: 'inside', xAxisIndex: allAxes, filterMode: 'none' },
      {
        type: 'slider',
        xAxisIndex: allAxes,
        filterMode: 'none',
        bottom: 8,
        height: 22,
        borderColor: border,
        textStyle: { color: muted, fontSize: 11 },
        dataBackground: { lineStyle: { color: border }, areaStyle: { color: border } },
        labelFormatter: (value: number) => new Date(value).toLocaleDateString('fr-FR', { day: 'numeric', month: 'short', year: '2-digit' }),
      },
    ],
    series: props.series.map(series => {
      const color = colorOf(series.color)
      const common = {
        id: series.key,
        name: series.label,
        xAxisIndex: series.panel,
        yAxisIndex: series.panel,
        color,
        data: series.points.map(point => ({ value: [point.time, point.value], details: point.details })),
        symbol: series.symbol ?? 'circle',
        symbolSize: series.symbolSize ?? 0,
        // Anneau couleur du fond : un point reste lisible sur la courbe ou un autre point.
        itemStyle: { color, borderColor: surface, borderWidth: series.kind === 'bars' ? 0 : 1.5 },
      }
      if (series.kind === 'step') {
        return { ...common, type: 'line', step: 'end', showSymbol: !!series.symbolSize, lineStyle: { width: 2 } }
      }
      if (series.kind === 'line') {
        return { ...common, type: 'line', showSymbol: !!series.symbolSize, lineStyle: { width: 2 } }
      }
      if (series.kind === 'bars') {
        return { ...common, type: 'bar', barMaxWidth: 18, itemStyle: { ...common.itemStyle, borderRadius: [3, 3, 0, 0] } }
      }
      return { ...common, type: 'scatter', symbolSize: series.symbolSize ?? 7 }
    }),
  }
}

function render() {
  if (!chart) return
  chart.setOption(buildOption(), { notMerge: true })
  applyWindow(props.window)
}

// Une courbe cumulée garde sa valeur entre deux points : la fenêtre compte aussi le dernier point avant elle.
function visibleRange(panel: number, window: ChartWindow): { min: number; max: number } | null {
  const values: number[] = []
  for (const series of props.series.filter(item => item.panel === panel)) {
    let before: number | null = null
    for (const point of series.points) {
      if (point.time < window.start) before = point.value
      else if (point.time <= window.end) values.push(point.value)
    }
    if (before !== null && series.kind === 'step') values.push(before)
  }
  if (values.length === 0) return null
  const min = Math.min(...values)
  const max = Math.max(...values)
  const pad = (max - min) * 0.08 || Math.abs(max) * 0.05 || 1
  return { min: Math.max(0, min - pad), max: max + pad }
}

// Axes verticaux calés sur la fenêtre visible (sauf ceux qui partent de zéro).
function fitAxes(window: ChartWindow) {
  if (!chart) return
  chart.setOption({
    yAxis: props.panels.map((panel, index) => {
      const range = panel.zeroBased ? null : visibleRange(index, window)
      return range ? { min: range.min, max: range.max } : { min: panel.zeroBased ? 0 : null, max: null }
    }),
  })
}

function applyWindow(window: ChartWindow | null) {
  if (!chart || !window) return
  lastWindow = window
  fitAxes(window)
  applying = true
  chart.dispatchAction({ type: 'dataZoom', startValue: window.start, endValue: window.end })
  applying = false
}

// Zoom fait dans le graphique : la fenêtre remonte au parent (tuiles, tableau, préréglage actif).
function onZoom() {
  if (!chart || applying) return
  const zoom = (chart.getOption() as { dataZoom: { startValue: number; endValue: number }[] }).dataZoom[0]
  const window = { start: zoom.startValue, end: zoom.endValue }
  if (lastWindow && lastWindow.start === window.start && lastWindow.end === window.end) return
  lastWindow = window
  fitAxes(window)
  emit('update:window', window)
}

let resizeObserver: ResizeObserver | null = null
let themeObserver: MutationObserver | null = null

onMounted(() => {
  if (!host.value) return
  chart = echarts.init(host.value, null, { locale: 'FR', renderer: 'canvas' })
  chart.on('datazoom', onZoom)
  render()
  resizeObserver = new ResizeObserver(() => chart?.resize())
  resizeObserver.observe(host.value)
  // Thème clair / sombre : les couleurs sont relues dans les variables CSS.
  themeObserver = new MutationObserver(render)
  themeObserver.observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme'] })
})

onBeforeUnmount(() => {
  resizeObserver?.disconnect()
  themeObserver?.disconnect()
  chart?.dispose()
  chart = null
})

watch(() => [props.series, props.panels, props.height], render)
watch(() => props.window, window => {
  if (window && (!lastWindow || lastWindow.start !== window.start || lastWindow.end !== window.end)) applyWindow(window)
})
</script>

<template>
  <div ref="root" class="time-series-chart">
    <div ref="host" :style="{ height: `${height ?? 420}px` }" />
  </div>
</template>

<style lang="scss" scoped>
// Palette validée (script dataviz) : même ordre et mêmes teintes que le graphique de la Bourse.
.time-series-chart {
  --c0: #257de0; --c1: #f47230; --c2: #00b894; --c3: #f2a600;
  width: 100%;
}

:root[data-theme='dark'] .time-series-chart {
  --c0: #338ced; --c1: #e76624; --c2: #00a888; --c3: #d28e05;
}
</style>
