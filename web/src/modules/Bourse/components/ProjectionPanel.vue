<script setup lang="ts">
import { computed, ref } from 'vue'
import { useBourseStore } from '../store/bourse.store'
import { project } from '../fetch/bourse.fetch'
import type { Projection, ProjectionScenario } from '../types/bourse.types'
import { formatDate, formatEuro, formatPercent, formatRate, formatSignedPercent } from '../utils/bourseFormat'
import { errorMessage } from '@/services/errorMessage'

const store = useBourseStore()

interface Allocation {
  instrumentId: number | null
  amount: number | null
}

const allocations = ref<Allocation[]>([{ instrumentId: store.instruments[0]?.id ?? null, amount: 10000 }])
const result = ref<Projection | null>(null)
const busy = ref(false)
const error = ref<string | null>(null)

const valid = computed(() =>
  allocations.value.length > 0 && allocations.value.every(a => a.instrumentId !== null && (a.amount ?? 0) > 0),
)

function add() {
  if (allocations.value.length < 10) allocations.value.push({ instrumentId: null, amount: null })
}

async function run() {
  if (!valid.value || busy.value) return
  busy.value = true
  error.value = null
  try {
    result.value = await project(allocations.value.map(a => ({ instrumentId: a.instrumentId as number, amount: a.amount as number })))
  } catch (e: any) {
    error.value = errorMessage(e, 'Prévision impossible')
  } finally {
    busy.value = false
  }
}

const scenarioAt = (scenarios: ProjectionScenario[], years: number) => scenarios.find(s => s.years === years)

// Somme des médianes : un ordre de grandeur, pas un scénario (les titres ne bougent pas ensemble).
const totalMedian = (years: number) =>
  result.value?.instruments.reduce((sum, i) => sum + (scenarioAt(i.scenarios, years)?.median ?? 0), 0) ?? 0
</script>

<template>
  <div class="projection">
    <section class="card">
      <h4>Et si j'investissais…</h4>
      <p v-if="store.instruments.length === 0" class="hint">Suis d'abord un titre dans l'onglet Instruments.</p>
      <form v-else class="allocations" @submit.prevent="run">
        <div v-for="(a, index) in allocations" :key="index" class="allocation">
          <input v-model.number="a.amount" type="number" min="1" step="any" placeholder="Montant" aria-label="Montant en euros" />
          <span>€ sur</span>
          <select v-model="a.instrumentId" aria-label="Titre">
            <option :value="null" disabled>Choisir un titre</option>
            <option v-for="i in store.instruments" :key="i.id" :value="i.id">{{ i.name }}</option>
          </select>
          <button v-if="allocations.length > 1" type="button" class="icon" aria-label="Retirer cette ligne" @click="allocations.splice(index, 1)">
            <i class="mdi mdi-close" aria-hidden="true" />
          </button>
        </div>
        <div class="form-actions">
          <button type="button" class="secondary" :disabled="allocations.length >= 10" @click="add">
            <i class="mdi mdi-plus" aria-hidden="true" /> Un autre titre
          </button>
          <button type="submit" :aria-busy="busy" :disabled="!valid || busy">Calculer</button>
        </div>
        <p v-if="error" class="error" role="alert">{{ error }}</p>
      </form>
    </section>

    <template v-if="result">
      <section v-for="i in result.instruments" :key="i.instrument.id" class="card">
        <h4>{{ formatEuro(i.amount) }} sur {{ i.instrument.name }}</h4>
        <p v-if="i.scenarios.length === 0" class="warning" role="note">
          <i class="mdi mdi-alert-outline" aria-hidden="true" />
          Pas assez de cours connus pour ce titre : aucune prévision possible (il est exclu du total ci-dessous).
        </p>
        <p v-else class="hint">
          Calculé sur {{ i.historyYears?.toLocaleString('fr-FR', { maximumFractionDigits: 1 }) }} an(s) de cours (depuis le {{ formatDate(i.historyFrom) }}) :
          rendement médian {{ formatSignedPercent(i.medianAnnualReturn) }} par an, volatilité {{ formatPercent(i.annualVolatility) }}.
        </p>
        <p v-if="i.scenarios.length && !i.reliable" class="warning" role="note">
          <i class="mdi mdi-alert-outline" aria-hidden="true" />
          Historique de moins de 5 ans : une bonne ou une mauvaise période récente fausse fortement la prévision.
        </p>
        <div v-if="i.scenarios.length" class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Dans</th>
                <th class="num">Pessimiste <small>1 chance sur 10 de faire pire</small></th>
                <th class="num">Médian</th>
                <th class="num">Optimiste <small>1 chance sur 10 de faire mieux</small></th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="s in i.scenarios" :key="s.years">
                <td>{{ s.years }} an{{ s.years > 1 ? 's' : '' }}</td>
                <td class="num">{{ formatEuro(s.pessimistic) }}</td>
                <td class="num strong">{{ formatEuro(s.median) }}</td>
                <td class="num">{{ formatEuro(s.optimistic) }}</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <section class="card">
        <h4>Comparé aux livrets ({{ formatEuro(result.totalAmount) }})</h4>
        <p class="hint">Taux actuel supposé constant, intérêts capitalisés chaque année, plafonds ignorés.</p>
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Dans</th>
                <th class="num">Bourse (médian)</th>
                <th v-for="s in result.savings" :key="s.code" class="num">{{ s.name }} <small>{{ formatRate(s.currentRate) }}</small></th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="years in result.horizons" :key="years">
                <td>{{ years }} an{{ years > 1 ? 's' : '' }}</td>
                <td class="num strong">{{ formatEuro(totalMedian(years)) }}</td>
                <td v-for="s in result.savings" :key="s.code" class="num">{{ formatEuro(scenarioAt(s.scenarios, years)?.median) }}</td>
              </tr>
            </tbody>
          </table>
        </div>
        <p class="hint">Les performances passées ne préjugent pas des performances futures : ce sont des ordres de grandeur, avant impôt.</p>
      </section>
    </template>
  </div>
</template>

<style lang="scss" scoped>
.projection { display: flex; flex-direction: column; gap: 1rem; }

.error { margin: 0; font-size: 0.85rem; color: var(--pico-del-color); }

.warning {
  margin: 0 0 0.5rem;
  padding: 0.5rem 0.75rem;
  font-size: 0.82rem;
  border-left: 3px solid #f2a600;
  background: color-mix(in srgb, #f2a600 12%, transparent);
  border-radius: 4px;
}

.allocations { display: flex; flex-direction: column; gap: 0.5rem; margin: 0; }

.allocation {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  input { margin: 0; width: 9rem; height: 2.2rem; padding: 0 0.6rem; }
  select { margin: 0; height: 2.2rem; padding: 0 2rem 0 0.6rem; max-width: 26rem; }
  span { white-space: nowrap; font-size: 0.9rem; }
  .icon { margin: 0; width: auto; padding: 0.2rem; background: transparent; border: 0; color: var(--pico-muted-color); &:hover { color: inherit; } }
}

.form-actions {
  display: flex;
  gap: 0.5rem;
  button { margin: 0; width: auto; padding: 0.35rem 1rem; font-size: 0.9rem; }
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

  .num {
    text-align: right;
    font-variant-numeric: tabular-nums;
    white-space: nowrap;
  }
}
</style>
