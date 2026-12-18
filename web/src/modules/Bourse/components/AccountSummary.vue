<script setup lang="ts">
import { computed } from 'vue'
import LineChart from './LineChart.vue'
import type { AccountSummary, Performance } from '../types/bourse.types'
import { formatDate, formatEuro, formatNumber, formatRate, formatSignedEuro, formatSignedPercent, gainClass } from '../utils/bourseFormat'

const props = defineProps<{ summary: AccountSummary }>()

const total = computed(() => props.summary.total)

interface ComparisonRow {
  key: string
  label: string
  detail: string
  performance: Performance | null
  mine?: boolean
}

// Mêmes versements, aux mêmes dates, placés ailleurs.
const comparison = computed<ComparisonRow[]>(() => [
  { key: 'mine', label: 'Mon portefeuille', detail: '', performance: total.value, mine: true },
  ...props.summary.savings.map(s => ({ key: s.code, label: s.name, detail: `${formatRate(s.currentRate)} aujourd'hui`, performance: s.performance })),
  ...props.summary.alternatives.map(a => ({
    key: `i${a.instrument.id}`,
    label: a.instrument.name,
    detail: a.performance ? a.instrument.isin : `Cours connus depuis le ${formatDate(a.historyFrom)} seulement`,
    performance: a.performance,
  })),
])

const difference = (other: Performance | null) =>
  other?.value == null || total.value.value == null ? null : other.value - total.value.value
</script>

<template>
  <div class="summary">
    <p v-if="summary.lots.length === 0" class="empty">Aucune opération sur ce compte : importe un relevé pour commencer.</p>

    <template v-else>
      <section class="kpis">
        <article>
          <span class="kpi-label">Versé</span>
          <strong>{{ formatEuro(total.invested) }}</strong>
        </article>
        <article>
          <span class="kpi-label">Valeur au {{ formatDate(summary.asOf) }}</span>
          <strong>{{ formatEuro(total.value) }}</strong>
        </article>
        <article>
          <span class="kpi-label">Gain</span>
          <strong :class="gainClass(total.gain)">{{ formatSignedEuro(total.gain) }}</strong>
          <small :class="gainClass(total.gainRate)">{{ formatSignedPercent(total.gainRate) }}</small>
        </article>
        <article>
          <span class="kpi-label">Rendement annuel</span>
          <strong :class="gainClass(total.annualizedReturn)">{{ formatSignedPercent(total.annualizedReturn) }}</strong>
          <small>{{ total.annualizedReturn == null ? 'calculé après 30 jours' : 'par an, depuis le 1er achat' }}</small>
        </article>
        <article>
          <span class="kpi-label">Frais payés</span>
          <strong>{{ formatEuro(total.fees) }}</strong>
          <small>déjà inclus dans le versé</small>
        </article>
      </section>

      <section class="card">
        <h4>Évolution</h4>
        <LineChart :chart="summary.chart" />
      </section>

      <section class="card">
        <h4>Et si j'avais placé ailleurs ?</h4>
        <p class="hint">Les mêmes sommes, versées aux mêmes dates. Livrets : intérêts par quinzaine, plafonds ignorés.</p>
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Placement</th>
                <th class="num">Valeur</th>
                <th class="num">Gain</th>
                <th class="num">Par an</th>
                <th class="num">Écart avec moi</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="row in comparison" :key="row.key" :class="{ mine: row.mine }">
                <td>
                  {{ row.label }}
                  <small v-if="row.detail">{{ row.detail }}</small>
                </td>
                <td class="num">{{ formatEuro(row.performance?.value) }}</td>
                <td class="num" :class="gainClass(row.performance?.gain)">{{ formatSignedEuro(row.performance?.gain) }}</td>
                <td class="num" :class="gainClass(row.performance?.annualizedReturn)">{{ formatSignedPercent(row.performance?.annualizedReturn) }}</td>
                <td class="num" :class="gainClass(row.mine ? null : difference(row.performance))">
                  {{ row.mine ? '' : formatSignedEuro(difference(row.performance)) }}
                </td>
              </tr>
            </tbody>
          </table>
        </div>
        <p class="hint">Pour comparer avec un autre ETF, suis-le dans l'onglet Instruments.</p>
      </section>

      <section v-if="summary.tax" class="card">
        <h4>Si je vends tout (PEA)</h4>
        <div class="tax">
          <div>
            <span class="kpi-label">Aujourd'hui</span>
            <strong>{{ formatEuro(summary.tax.netIfSoldNow) }}</strong>
            <small>après {{ formatEuro(summary.tax.taxNow) }} d'impôt et prélèvements</small>
          </div>
          <div>
            <span class="kpi-label">{{ summary.tax.fiveYearsReached ? 'PEA de plus de 5 ans' : `À partir du ${formatDate(summary.tax.fiveYearsOn)}` }}</span>
            <strong>{{ formatEuro(summary.tax.netIfSoldAfterFiveYears) }}</strong>
            <small>après {{ formatEuro(summary.tax.taxAfterFiveYears) }} de prélèvements sociaux</small>
          </div>
        </div>
        <p class="hint">Gains imposés à 31,4 % avant 5 ans (12,8 % + 18,6 %), 18,6 % de prélèvements sociaux après. Une vente avant 5 ans clôture le PEA.</p>
      </section>

      <section class="card">
        <h4>Titres détenus</h4>
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Titre</th>
                <th class="num">Quantité</th>
                <th class="num">Dernier cours</th>
                <th class="num">Versé</th>
                <th class="num">Valeur</th>
                <th class="num">Gain</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="h in summary.holdings" :key="h.instrument.id">
                <td>{{ h.instrument.name }} <small>{{ h.instrument.isin }}</small></td>
                <td class="num">{{ formatNumber(h.quantity) }}</td>
                <td class="num">{{ formatEuro(h.lastClose) }} <small>{{ formatDate(h.lastCloseDate) }}</small></td>
                <td class="num">{{ formatEuro(h.performance.invested) }}</td>
                <td class="num">{{ formatEuro(h.performance.value) }}</td>
                <td class="num" :class="gainClass(h.performance.gain)">
                  {{ formatSignedEuro(h.performance.gain) }} <small>{{ formatSignedPercent(h.performance.gainRate) }}</small>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <section class="card">
        <h4>Achats</h4>
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Date</th>
                <th>Titre</th>
                <th class="num">Quantité</th>
                <th class="num">Prix</th>
                <th class="num">Frais</th>
                <th class="num">Versé</th>
                <th class="num">Valeur</th>
                <th class="num">Gain</th>
                <th class="num">Par an</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="lot in summary.lots" :key="lot.operationId">
                <td>{{ formatDate(lot.date) }}</td>
                <td>{{ lot.instrument.name }}</td>
                <td class="num">{{ formatNumber(lot.quantity) }}</td>
                <td class="num">{{ formatEuro(lot.price) }}</td>
                <td class="num">{{ formatEuro(lot.performance.fees) }}</td>
                <td class="num">{{ formatEuro(lot.performance.invested) }}</td>
                <td class="num">{{ formatEuro(lot.performance.value) }}</td>
                <td class="num" :class="gainClass(lot.performance.gain)">
                  {{ formatSignedEuro(lot.performance.gain) }} <small>{{ formatSignedPercent(lot.performance.gainRate) }}</small>
                </td>
                <td class="num" :class="gainClass(lot.performance.annualizedReturn)">{{ formatSignedPercent(lot.performance.annualizedReturn) }}</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>
    </template>
  </div>
</template>

<style lang="scss" scoped>
.summary {
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

.empty {
  color: var(--pico-muted-color);
  text-align: center;
  padding: 2rem 0;
}

.kpis {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(170px, 1fr));
  gap: 0.75rem;

  article {
    margin: 0;
    padding: 0.85rem 1rem;
    display: flex;
    flex-direction: column;
    gap: 0.15rem;

    strong { font-size: 1.35rem; font-variant-numeric: tabular-nums; }
    small { font-size: 0.75rem; color: var(--pico-muted-color); }
  }
}

.kpi-label {
  font-size: 0.78rem;
  color: var(--pico-muted-color);
}

.tax {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(220px, 1fr));
  gap: 0.75rem;
  margin-bottom: 0.5rem;

  div { display: flex; flex-direction: column; gap: 0.15rem; }
  strong { font-size: 1.2rem; font-variant-numeric: tabular-nums; }
  small { font-size: 0.75rem; color: var(--pico-muted-color); }
}

.card {
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-card-border-color);
  border-radius: var(--pico-border-radius);
  padding: 1rem;

  h4 { margin: 0 0 0.6rem; font-size: 0.95rem; }
}

.hint {
  margin: 0 0 0.5rem;
  font-size: 0.78rem;
  color: var(--pico-muted-color);
}

// Le reset global met padding et interligne des cellules à zéro.
.table-wrap {
  overflow-x: auto;

  table {
    width: 100%;
    margin: 0 0 0.5rem;
    font-size: 0.85rem;
    border-collapse: collapse;
  }

  th, td {
    padding: 0.45rem 0.6rem;
    line-height: 1.35;
    text-align: left;
    vertical-align: middle;
    border-bottom: 1px solid var(--pico-muted-border-color);
  }

  th {
    font-size: 0.75rem;
    font-weight: 500;
    color: var(--pico-muted-color);
    white-space: nowrap;
    vertical-align: bottom;
  }

  th small, td small {
    display: block;
    width: auto;
    font-size: 0.72rem;
    font-weight: 400;
    color: var(--pico-muted-color);
  }

  tr.mine td { font-weight: 600; }

  .num {
    text-align: right;
    font-variant-numeric: tabular-nums;
    white-space: nowrap;
  }
}

.gain-up { color: var(--pico-ins-color); }
.gain-down { color: var(--pico-del-color); }
</style>
