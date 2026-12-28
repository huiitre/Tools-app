<script setup lang="ts">
import { ref } from 'vue'
import { useBourseStore } from '../store/bourse.store'
import { formatDate, formatEuro } from '../utils/bourseFormat'
import toast from '@/services/toast'
import { errorMessage } from '@/services/errorMessage'

const store = useBourseStore()
const isin = ref('')
const busy = ref(false)
const error = ref<string | null>(null)
const confirmId = ref<number | null>(null)

async function follow() {
  const value = isin.value.trim()
  if (!value || busy.value) return
  busy.value = true
  error.value = null
  try {
    const instrument = await store.followInstrument(value)
    toast.success(`${instrument.name} suivi`)
    isin.value = ''
  } catch (e: any) {
    error.value = errorMessage(e, 'Ajout impossible')
  } finally {
    busy.value = false
  }
}

async function unfollow(instrumentId: number) {
  confirmId.value = null
  try {
    await store.unfollowInstrument(instrumentId)
  } catch (e: any) {
    toast.error(errorMessage(e, 'Retrait impossible'))
  }
}
</script>

<template>
  <div class="instruments">
    <section class="card">
      <h4>Suivre un ETF ou une action</h4>
      <p class="hint">
        Un titre suivi est comparé à ton portefeuille et utilisable dans la prévision. Les titres de tes relevés sont suivis
        automatiquement. Cours de clôture quotidiens, source Yahoo Finance.
      </p>
      <form class="follow" @submit.prevent="follow">
        <input v-model="isin" type="text" maxlength="12" placeholder="ISIN, ex. LU1681043599" aria-label="ISIN" :disabled="busy" />
        <button type="submit" :aria-busy="busy" :disabled="busy || !isin.trim()">Suivre</button>
      </form>
      <p v-if="error" class="error" role="alert">{{ error }}</p>
    </section>

    <section class="card">
      <h4>Mes titres suivis</h4>
      <p v-if="store.instruments.length === 0" class="hint">Aucun titre suivi.</p>
      <div v-else class="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Titre</th>
              <th>Ticker</th>
              <th class="num">Dernier cours</th>
              <th>Historique depuis</th>
              <th />
            </tr>
          </thead>
          <tbody>
            <tr v-for="i in store.instruments" :key="i.id">
              <td>{{ i.name }} <small>{{ i.isin }}</small></td>
              <td>{{ i.ticker }}</td>
              <td class="num">{{ formatEuro(i.lastClose) }} <small>{{ formatDate(i.lastCloseDate) }}</small></td>
              <td>{{ formatDate(i.historyFrom) }}</td>
              <td class="actions">
                <template v-if="confirmId === i.id">
                  <button type="button" class="secondary" @click="confirmId = null">Annuler</button>
                  <button type="button" class="danger" @click="unfollow(i.id)">Ne plus suivre</button>
                </template>
                <button v-else type="button" class="icon" :aria-label="`Ne plus suivre ${i.name}`" title="Ne plus suivre" @click="confirmId = i.id">
                  <i class="mdi mdi-eye-off-outline" aria-hidden="true" />
                </button>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
      <p class="hint">Un titre présent dans un relevé reste visible dans la synthèse du compte même s'il n'est plus suivi.</p>
    </section>
  </div>
</template>

<style lang="scss" scoped>
.instruments { display: flex; flex-direction: column; gap: 1rem; }

.error { margin: 0.5rem 0 0; font-size: 0.85rem; color: var(--pico-del-color); }

.follow {
  display: flex;
  gap: 0.5rem;
  max-width: 420px;
  margin: 0;
  input { margin: 0; height: 2.2rem; padding: 0 0.6rem; text-transform: uppercase; }
  button { margin: 0; width: auto; height: 2.2rem; padding: 0 1rem; }
}

.actions {
  text-align: right;
  white-space: nowrap;
  button { margin: 0 0 0 0.35rem; width: auto; padding: 0.2rem 0.6rem; font-size: 0.8rem; }
  .icon { background: transparent; border: 0; color: var(--pico-muted-color); font-size: 1.1rem; &:hover { color: inherit; } }
  .danger { background: var(--pico-del-color); border-color: var(--pico-del-color); color: #fff; }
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
