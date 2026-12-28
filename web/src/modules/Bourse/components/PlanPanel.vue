<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useBourseStore } from '../store/bourse.store'
import { fetchContributions, projectPlan, saveContributions } from '../fetch/bourse.fetch'
import type { PlanProjection } from '../types/bourse.types'
import { formatEuro, formatPercent, formatRate, formatSignedPercent } from '../utils/bourseFormat'
import LineChart from './LineChart.vue'
import { errorMessage } from '@/services/errorMessage'

// Mon plan : un point de départ (un compte ou une mise saisie) et des versements mensuels enregistrés, projetés sur 10 ans.
const store = useBourseStore()
const MAX_LINES = 10

type StartMode = 'account' | 'manual' | 'none'

interface Line {
  instrumentId: number | null
  amount: number | null
}

const startMode = ref<StartMode>(store.accounts.length ? 'account' : 'manual')
const accountId = ref<number | null>(store.selectedAccountId ?? store.accounts[0]?.id ?? null)
const initial = ref<Line[]>([{ instrumentId: store.instruments[0]?.id ?? null, amount: null }])
const monthly = ref<Line[]>([])
const result = ref<PlanProjection | null>(null)
const busy = ref(false)
const error = ref<string | null>(null)

const filled = (lines: Line[]) => lines.filter(l => l.instrumentId !== null && (l.amount ?? 0) > 0)
const complete = (lines: Line[]) => lines.every(l => l.instrumentId !== null && (l.amount ?? 0) > 0)

const valid = computed(() => {
  if (!complete(monthly.value)) return false
  if (startMode.value === 'manual' && !complete(initial.value)) return false
  if (startMode.value === 'account' && accountId.value === null) return false
  return startMode.value !== 'none' || monthly.value.length > 0
})

const yearlyTotal = computed(() => filled(monthly.value).reduce((sum, l) => sum + (l.amount as number), 0) * 12)

onMounted(async () => {
  try {
    const saved = await fetchContributions()
    monthly.value = saved.map(c => ({ instrumentId: c.instrument.id, amount: c.monthlyAmount }))
  } catch (e: any) {
    error.value = errorMessage(e, 'Versements mensuels illisibles')
    return
  }
  if (valid.value) await run(false)
})

async function run(save = true) {
  if (!valid.value || busy.value) return
  busy.value = true
  error.value = null
  try {
    const monthlyLines = filled(monthly.value).map(l => ({ instrumentId: l.instrumentId as number, monthlyAmount: l.amount as number }))
    // Les versements mensuels sont enregistrés à chaque calcul : ils sont retrouvés à la prochaine visite.
    if (save) await saveContributions(monthlyLines)
    result.value = await projectPlan({
      accountId: startMode.value === 'account' ? accountId.value : null,
      initial: startMode.value === 'manual'
        ? filled(initial.value).map(l => ({ instrumentId: l.instrumentId as number, amount: l.amount as number }))
        : [],
      monthly: monthlyLines,
    })
  } catch (e: any) {
    error.value = errorMessage(e, 'Prévision impossible')
  } finally {
    busy.value = false
  }
}

// Livret A et LDDS ont les mêmes taux : une seule colonne pour les deux.
const savingsColumns = computed(() => {
  const columns: { name: string; rate: number; values: number[] }[] = []
  for (const s of result.value?.savings ?? []) {
    const twin = columns.find(c => c.rate === s.currentRate && c.values.join() === s.values.join())
    if (twin) twin.name += ' / ' + s.name
    else columns.push({ name: s.name, rate: s.currentRate, values: s.values })
  }
  return columns
})

// Une part s'achète entière : un versement inférieur à son prix n'en achète aucune ce mois-là.
const tooSmall = computed(() =>
  (result.value?.instruments ?? []).filter(i => i.monthly > 0 && i.lastClose !== null && i.monthly < i.lastClose),
)
const shortHistory = computed(() => (result.value?.instruments ?? []).filter(i => i.historyYears !== null && !i.reliable))
const noHistory = computed(() => (result.value?.instruments ?? []).filter(i => i.historyYears === null))
</script>

<template>
  <section class="card plan">
    <h4>Mon plan</h4>
    <p v-if="store.instruments.length === 0 && store.accounts.length === 0" class="hint">
      Crée un compte ou suis un titre dans l'onglet Instruments pour faire une prévision.
    </p>
    <form v-else class="plan-form" @submit.prevent="run()">
      <fieldset>
        <legend>Point de départ</legend>
        <div class="start">
          <select v-model="startMode" aria-label="Point de départ">
            <option v-if="store.accounts.length" value="account">Mon compte, à sa valeur du jour</option>
            <option value="manual">Une mise de départ</option>
            <option value="none">Rien, seulement des versements</option>
          </select>
          <select v-if="startMode === 'account' && store.accounts.length > 1" v-model="accountId" aria-label="Compte">
            <option v-for="a in store.accounts" :key="a.id" :value="a.id">{{ a.label }} · {{ a.kind }}</option>
          </select>
        </div>
        <template v-if="startMode === 'manual'">
          <div v-for="(l, index) in initial" :key="index" class="line">
            <input v-model.number="l.amount" type="number" min="1" step="any" placeholder="Montant" aria-label="Mise de départ en euros" />
            <span>€ sur</span>
            <select v-model="l.instrumentId" aria-label="Titre">
              <option :value="null" disabled>Choisir un titre</option>
              <option v-for="i in store.instruments" :key="i.id" :value="i.id">{{ i.name }}</option>
            </select>
            <button v-if="initial.length > 1" type="button" class="icon" aria-label="Retirer cette mise" @click="initial.splice(index, 1)">
              <i class="mdi mdi-close" aria-hidden="true" />
            </button>
          </div>
          <button type="button" class="secondary add" :disabled="initial.length >= MAX_LINES" @click="initial.push({ instrumentId: null, amount: null })">
            <i class="mdi mdi-plus" aria-hidden="true" /> Une autre mise
          </button>
        </template>
      </fieldset>

      <fieldset>
        <legend>Versements mensuels</legend>
        <p v-if="store.instruments.length === 0" class="hint">Suis d'abord un titre dans l'onglet Instruments.</p>
        <div v-for="(l, index) in monthly" :key="index" class="line">
          <input v-model.number="l.amount" type="number" min="1" step="any" placeholder="Montant" aria-label="Versement mensuel en euros" />
          <span>€ par mois sur</span>
          <select v-model="l.instrumentId" aria-label="Titre">
            <option :value="null" disabled>Choisir un titre</option>
            <option v-for="i in store.instruments" :key="i.id" :value="i.id">{{ i.name }}</option>
          </select>
          <button type="button" class="icon" aria-label="Retirer ce versement" @click="monthly.splice(index, 1)">
            <i class="mdi mdi-close" aria-hidden="true" />
          </button>
        </div>
        <div class="monthly-actions">
          <button
            v-if="store.instruments.length"
            type="button"
            class="secondary add"
            :disabled="monthly.length >= MAX_LINES"
            @click="monthly.push({ instrumentId: null, amount: null })"
          >
            <i class="mdi mdi-plus" aria-hidden="true" /> Un versement mensuel
          </button>
          <small v-if="yearlyTotal > 0">soit {{ formatEuro(yearlyTotal) }} par an</small>
        </div>
      </fieldset>

      <div class="form-actions">
        <button type="submit" :aria-busy="busy" :disabled="!valid || busy">Calculer</button>
        <small>Les versements mensuels sont enregistrés à chaque calcul.</small>
      </div>
      <p v-if="error" class="error" role="alert">{{ error }}</p>
    </form>

    <template v-if="result">
      <p class="hint">
        Départ {{ formatEuro(result.initial) }}<template v-if="result.monthly > 0">, puis {{ formatEuro(result.monthly) }} par mois</template>.
        Simulation de milliers d'évolutions possibles, tirées des cours passés de chaque titre ; courtage ignoré, avant impôt.
      </p>
      <p v-for="i in tooSmall" :key="'small' + i.instrument.id" class="warning" role="note">
        <i class="mdi mdi-alert-outline" aria-hidden="true" />
        {{ formatEuro(i.monthly) }} par mois n'achète pas une part de {{ i.instrument.name }} ({{ formatEuro(i.lastClose) }}) :
        il faudrait regrouper les achats tous les {{ Math.ceil((i.lastClose as number) / i.monthly) }} mois.
      </p>
      <p v-if="shortHistory.length" class="warning" role="note">
        <i class="mdi mdi-alert-outline" aria-hidden="true" />
        Moins de 5 ans de cours pour {{ shortHistory.map(i => i.instrument.name).join(', ') }} : une bonne ou une mauvaise période récente fausse fortement la prévision.
      </p>
      <p v-if="noHistory.length" class="warning" role="note">
        <i class="mdi mdi-alert-outline" aria-hidden="true" />
        Pas assez de cours pour {{ noHistory.map(i => i.instrument.name).join(', ') }} : compté sans évolution.
      </p>

      <LineChart :chart="result.chart" />

      <div class="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Dans</th>
              <th class="num">Versé</th>
              <th class="num">Pessimiste <small>1 chance sur 10 de faire pire</small></th>
              <th class="num">Médian</th>
              <th class="num">Optimiste <small>1 chance sur 10 de faire mieux</small></th>
              <th v-for="c in savingsColumns" :key="c.name" class="num">{{ c.name }} <small>{{ formatRate(c.rate) }}</small></th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="(s, index) in result.scenarios" :key="s.years">
              <td>{{ s.years }} an{{ s.years > 1 ? 's' : '' }}</td>
              <td class="num">{{ formatEuro(s.invested) }}</td>
              <td class="num">{{ formatEuro(s.pessimistic) }}</td>
              <td class="num strong">{{ formatEuro(s.median) }}</td>
              <td class="num">{{ formatEuro(s.optimistic) }}</td>
              <td v-for="c in savingsColumns" :key="c.name" class="num">{{ formatEuro(c.values[index]) }}</td>
            </tr>
          </tbody>
        </table>
      </div>
      <p class="hint">Livrets : mêmes versements au taux actuel supposé constant, plafonds ignorés.</p>

      <template v-if="result.instruments.length > 1">
        <h5>Par titre (médian)</h5>
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Titre</th>
                <th class="num">Départ</th>
                <th class="num">Par mois</th>
                <th class="num">Rendement <small>médian par an</small></th>
                <th class="num">Volatilité</th>
                <th v-for="s in result.scenarios" :key="s.years" class="num">{{ s.years }} an{{ s.years > 1 ? 's' : '' }}</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="i in result.instruments" :key="i.instrument.id">
                <td>{{ i.instrument.name }}</td>
                <td class="num">{{ formatEuro(i.initial) }}</td>
                <td class="num">{{ formatEuro(i.monthly) }}</td>
                <td class="num">{{ formatSignedPercent(i.medianAnnualReturn) }}</td>
                <td class="num">{{ formatPercent(i.annualVolatility) }}</td>
                <td v-for="(m, index) in i.medians" :key="index" class="num">{{ formatEuro(m) }}</td>
              </tr>
            </tbody>
          </table>
        </div>
        <p class="hint">Chaque titre est simulé seul avec ses propres montants : la somme des médians diffère un peu du médian total.</p>
      </template>
    </template>
  </section>
</template>

<style lang="scss" scoped>
.plan { display: flex; flex-direction: column; gap: 0.75rem; }

.plan-form { display: flex; flex-direction: column; gap: 0.75rem; margin: 0; }

fieldset {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
  margin: 0;
  padding: 0;
  border: 0;
}

legend {
  margin-bottom: 0.4rem;
  font-size: 0.8rem;
  font-weight: 600;
  color: var(--pico-muted-color);
}

.start, .line {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 0.5rem;
  select { margin: 0; width: auto; height: 2.2rem; padding: 0 2rem 0 0.6rem; max-width: 26rem; }
}

.line {
  input { margin: 0; width: 9rem; height: 2.2rem; padding: 0 0.6rem; }
  span { white-space: nowrap; font-size: 0.9rem; }
  .icon { margin: 0; width: auto; padding: 0.2rem; background: transparent; border: 0; color: var(--pico-muted-color); &:hover { color: inherit; } }
}

.monthly-actions, .form-actions {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 0.75rem;
  small { width: auto; font-size: 0.78rem; color: var(--pico-muted-color); }
}

button.add, .form-actions button { margin: 0; width: auto; padding: 0.35rem 1rem; font-size: 0.9rem; }
button.add { align-self: flex-start; }

.error { margin: 0; font-size: 0.85rem; color: var(--pico-del-color); }

.warning {
  margin: 0;
  padding: 0.5rem 0.75rem;
  font-size: 0.82rem;
  border-left: 3px solid #f2a600;
  background: color-mix(in srgb, #f2a600 12%, transparent);
  border-radius: 4px;
}

.card {
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-card-border-color);
  border-radius: var(--pico-border-radius);
  padding: 1rem;

  h4 { margin: 0; font-size: 0.95rem; }
}

h5 { margin: 0.5rem 0 0; font-size: 0.9rem; }

.hint {
  margin: 0;
  font-size: 0.78rem;
  color: var(--pico-muted-color);
}

// Le reset global met padding et interligne des cellules à zéro.
.table-wrap {
  overflow-x: auto;

  table {
    width: 100%;
    margin: 0;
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

  th small {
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

  .strong { font-weight: 600; }
}
</style>
