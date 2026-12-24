<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import TimeSeriesChart from '@/components/charts/TimeSeriesChart.vue'
import type { ChartWindow } from '@/components/charts/timeSeriesChart.types'
import { formatCreditsAxis } from '@/modules/EliteDangerous/shared/utils/formatCredits'
import type { BalanceProjection, CarrierFinance } from '../types/fleetCarrier.types'
import { balanceSeries } from '../utils/balanceChart'
import { formatDay, formatMoment } from '../utils/carrierDates'

// Banque du carrier et sa baisse prévue, semaine par semaine.
const props = defineProps<{
  finance: CarrierFinance | null
  projection: BalanceProjection | null
}>()

const PANELS = [{ label: 'Solde (cr)', weight: 1, zeroBased: true }]

const series = computed(() => props.projection ? balanceSeries(props.projection, Date.now()) : [])
// Une seule semaine couverte, ou aucune : rien à tracer.
const hasChart = computed(() => (series.value[0]?.points.length ?? 0) > 1)
const fullWindow = computed<ChartWindow | null>(() => {
  const points = series.value[0]?.points ?? []
  return points.length > 1 ? { start: points[0].time, end: points[points.length - 1].time } : null
})
const window = ref<ChartWindow | null>(null)
watch(fullWindow, value => { window.value = value }, { immediate: true })

function withDuration(text: string, duration: string | null): string {
  return duration ? `${text} (${duration})` : text
}

const figures = computed(() => {
  const projection = props.projection
  if (!projection) return []
  return [
    { label: 'Entretien par semaine', value: `${projection.weeklyUpkeep.toLocaleString('fr-FR')} cr` },
    { label: 'Semaines couvertes', value: withDuration(String(projection.weeksCovered), projection.coveredDuration) },
    { label: 'Sous le seuil', value: projection.thresholdReachedAt ? `le ${formatDay(projection.thresholdReachedAt)}` : 'déjà atteint' },
    { label: 'Solde épuisé', value: projection.emptyAt ? `le ${formatDay(projection.emptyAt)}` : '—' },
  ]
})
</script>

<template>
  <section class="card" :class="{ low: projection?.belowThreshold }">
    <h4><i class="mdi mdi-bank" aria-hidden="true" />Banque</h4>
    <p v-if="!finance" class="muted">Solde encore jamais lu : ouvre la gestion du carrier en jeu.</p>
    <template v-else>
      <p v-if="projection?.belowThreshold" class="warning" role="alert">
        <i class="mdi mdi-alert" aria-hidden="true" />
        Solde sous ton seuil : {{ withDuration(`${projection.weeksCovered} semaine${projection.weeksCovered > 1 ? 's' : ''}`, projection.coveredDuration) }} d'entretien en banque, {{ withDuration(String(projection.thresholdWeeks), projection.thresholdDuration) }} attendues.
      </p>
      <ul class="figures">
        <li>
          <span class="muted">Solde</span>
          <strong class="amount">{{ finance.balance.toLocaleString('fr-FR') }} cr</strong>
        </li>
        <li>
          <span class="muted">Disponible</span>
          <strong>{{ finance.availableBalance.toLocaleString('fr-FR') }} cr</strong>
        </li>
        <li v-for="figure in figures" :key="figure.label">
          <span class="muted">{{ figure.label }}</span>
          <strong>{{ figure.value }}</strong>
        </li>
      </ul>
      <TimeSeriesChart v-if="hasChart" :panels="PANELS" :series="series" :format-axis="formatCreditsAxis" :window="window" :height="260" @update:window="window = $event" />
      <p class="muted note">
        Solde relevé le {{ formatMoment(finance.at) }}.
        <template v-if="projection && projection.estimatedBalance !== finance.balance">Estimé à {{ projection.estimatedBalance.toLocaleString('fr-FR') }} cr après les prélèvements passés depuis.</template>
        Prélèvement chaque jeudi ; prévision hors recettes des visiteurs et hors coût des sauts.
      </p>
    </template>
  </section>
</template>

<style lang="scss" scoped>
.low { border-color: #e5484d !important; }
.warning { margin: 0 0 0.75rem; color: #e5484d; font-weight: 600; }

.figures {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-end;
  gap: 0.75rem 2rem;
  margin: 0 0 0.75rem;
  padding: 0;

  li { display: flex; flex-direction: column; margin: 0; list-style: none; }
  strong { font-size: 1.1rem; line-height: 1.5; font-variant-numeric: tabular-nums; }
}

.figures .amount { color: #d9a514; font-size: 1.5rem; line-height: 1.3; }
.note { margin: 0.5rem 0 0; }
</style>
