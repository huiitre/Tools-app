<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref } from 'vue'
import toast from '@/services/toast'
import { errorMessage } from '@/services/errorMessage'
import { formatNumber } from '@/utils/formatNumber'
import { coreHubConnection } from '@/modules/Core/Realtime/infrastructure/coreHubConnection'
import { cancelSpanshImport, fetchLatestSpanshImport, startSpanshImport } from '../fetch/spanshImport.fetch'
import type { SpanshImport, SpanshImportStatus } from '../types/spanshImport.types'

// Import en tâche de fond sur le serveur : l'état affiché vient toujours de lui, page rafraîchie ou non.
const TOPIC = 'elite.spansh-import'
const PROGRESS_EVENT = 'EliteDangerous.SpanshImportProgress'
// Le serveur envoie l'avancement chaque seconde : au-delà, l'état est redemandé (connexion perdue, API redémarrée).
const SILENCE_MS = 10_000

const STATUS_LABELS: Record<SpanshImportStatus, string> = {
  RUNNING: 'Import en cours',
  COMPLETED: 'Dernier import terminé',
  CANCELLED: 'Dernier import arrêté',
  INTERRUPTED: 'Dernier import interrompu par un redémarrage du serveur',
  FAILED: 'Dernier import en échec',
}

const latest = ref<SpanshImport | null>(null)
const maxAgeDays = ref(0)
const sending = ref(false)
let silenceTimer: ReturnType<typeof setTimeout> | undefined
let mounted = false

const running = computed(() => latest.value?.status === 'RUNNING')
const percent = computed(() => ((latest.value?.progress ?? 0) * 100).toLocaleString('fr-FR', { minimumFractionDigits: 1, maximumFractionDigits: 1 }))

function apply(value: SpanshImport | null) {
  if (!mounted) return
  latest.value = value
  clearTimeout(silenceTimer)
  if (running.value) silenceTimer = setTimeout(refresh, SILENCE_MS)
}

async function refresh() {
  try {
    apply((await fetchLatestSpanshImport()).data || null)
  } catch {
    // API injoignable : l'état affiché reste, nouvel essai plus tard.
    apply(latest.value)
  }
}

async function start() {
  sending.value = true
  try {
    apply((await startSpanshImport(maxAgeDays.value)).data)
  } catch (e) {
    toast.error(errorMessage(e, 'Import impossible'))
    await refresh()
  } finally {
    sending.value = false
  }
}

async function cancel() {
  sending.value = true
  try {
    await cancelSpanshImport()
  } catch (e) {
    toast.error(errorMessage(e, 'Arrêt impossible'))
  } finally {
    sending.value = false
  }
}

function duration(seconds: number): string {
  if (seconds < 60) return `${seconds} s`
  const minutes = Math.floor(seconds / 60)
  if (minutes < 60) return `${minutes} min ${String(seconds % 60).padStart(2, '0')}`
  return `${Math.floor(minutes / 60)} h ${String(minutes % 60).padStart(2, '0')}`
}

const dateTime = (value: string) => new Date(value).toLocaleString('fr-FR', { dateStyle: 'short', timeStyle: 'short' })

onMounted(() => {
  mounted = true
  coreHubConnection.on<SpanshImport>(PROGRESS_EVENT, apply)
  coreHubConnection.followTopic(TOPIC)
  refresh()
})

onUnmounted(() => {
  mounted = false
  clearTimeout(silenceTimer)
  coreHubConnection.unfollowTopic(TOPIC)
  coreHubConnection.off(PROGRESS_EVENT)
})
</script>

<template>
  <section>
    <h3>Import depuis Spansh</h3>
    <div class="card">
      <p class="hint">
        Complète la base avec le Powerplay et les marchés de toute la galaxie habitée. Une donnée plus récente n'est jamais
        remplacée. L'import continue sur le serveur même si cette page est fermée.
      </p>

      <form v-if="!running" @submit.prevent="start">
        <label>
          Âge maximum des données, en jours
          <input v-model.number="maxAgeDays" type="number" min="0" max="3650" step="1" required />
        </label>
        <p class="hint">0 : tout importer.</p>
        <button type="submit" :aria-busy="sending" :disabled="sending">Importer depuis Spansh</button>
      </form>

      <div v-if="latest" class="state">
        <p class="status" :class="latest.status.toLowerCase()" role="status">{{ STATUS_LABELS[latest.status] }}</p>

        <div v-if="running" class="progress">
          <progress :value="latest.progress" max="1" aria-label="Avancement de l'import" />
          <strong>{{ percent }} %</strong>
        </div>

        <dl>
          <div v-if="!running && latest.status !== 'COMPLETED'"><dt>Avancement</dt><dd>{{ percent }} %</dd></div>
          <div><dt>Lancé</dt><dd>{{ dateTime(latest.startedAt) }}<template v-if="latest.startedBy"> par {{ latest.startedBy }}</template></dd></div>
          <div v-if="running || latest.finishedAt"><dt>Durée</dt><dd>{{ duration(latest.elapsedSeconds) }}</dd></div>
          <div v-if="running"><dt>Temps restant</dt><dd>{{ latest.remainingSeconds === null ? 'calcul en cours' : `environ ${duration(latest.remainingSeconds)}` }}</dd></div>
          <div><dt>Données</dt><dd>{{ latest.maxAgeDays === 0 ? 'toutes' : `moins de ${latest.maxAgeDays} jours` }}</dd></div>
          <div><dt>Powerplay enregistrés</dt><dd>{{ formatNumber(latest.powerplaySaved) }}</dd></div>
          <div><dt>Marchés enregistrés</dt><dd>{{ formatNumber(latest.marketsSaved) }}</dd></div>
          <div><dt>Ignorés</dt><dd title="Trop vieux, ou pas plus récents que ceux en base">{{ formatNumber(latest.skipped) }}</dd></div>
        </dl>

        <button v-if="running" type="button" class="outline secondary" :aria-busy="sending" :disabled="sending" @click="cancel">Arrêter</button>
      </div>
    </div>
  </section>
</template>

<style lang="scss" scoped>
h3 { margin-bottom: 1rem; }

.card {
  display: flex;
  flex-direction: column;
  gap: 1rem;
  padding: 1rem;
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-card-border-color);
  border-radius: var(--pico-border-radius);
  font-size: 0.85rem;
}

form, label, .hint { margin: 0; }

.hint {
  font-size: 0.8rem;
  color: var(--pico-muted-color);
}

input {
  display: block;
  width: 6rem;
  height: 2rem;
  margin: 0.25rem 0;
  padding: 0 0.6rem;
  font-size: 0.85rem;
}

button {
  width: auto;
  height: 2rem;
  margin: 0.75rem 0 0;
  padding: 0 0.9rem;
  font-size: 0.85rem;
}

.status {
  margin: 0 0 0.5rem;
  font-weight: 600;

  &.completed { color: var(--pico-ins-color); }
  &.failed, &.interrupted { color: var(--pico-del-color); }
}

.progress {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  margin-bottom: 0.75rem;
  font-variant-numeric: tabular-nums;

  progress { flex: 1; margin: 0; }
}

dl {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem 1.5rem;
  margin: 0;
  font-variant-numeric: tabular-nums;
}

dt { margin-bottom: 0.2rem; font-size: 0.75rem; font-weight: 400; color: var(--pico-muted-color); }
dd { margin: 0; }
</style>
