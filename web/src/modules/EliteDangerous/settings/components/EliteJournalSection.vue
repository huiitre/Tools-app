<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import toast from '@/services/toast'
import { useEliteJournalStore } from '@/modules/EliteDangerous/journal/journal.store'
import type { JournalState } from '@/modules/EliteDangerous/journal/journal.types'

const STATE_LABELS: Record<JournalState, string> = {
  'stopped': 'Lecture arrêtée',
  'folder-missing': 'Dossier introuvable : indiquez-le ci-dessous',
  'waiting': 'Dossier trouvé, aucun journal pour le moment',
  'reading': 'Lecture en cours',
}

const journal = useEliteJournalStore()
const supported = window.electron !== undefined

const folder = ref('')
const saving = ref(false)

const isCustom = computed(() => journal.status.customFolder !== null)
const canSave = computed(() => {
  const value = folder.value.trim()
  return value !== '' && value !== journal.status.folder && !saving.value
})

watch(() => journal.status.folder, (value) => { folder.value = value ?? '' }, { immediate: true })

async function apply(value: string | null) {
  saving.value = true
  try {
    const result = await journal.setFolder(value)
    if (result.success) toast.success('Dossier du journal enregistré')
    else toast.error(result.error ?? 'Enregistrement impossible')
  } finally {
    saving.value = false
  }
}

async function browse() {
  const selected = await journal.browseFolder()
  if (selected) folder.value = selected
}
</script>

<template>
  <section class="elite-journal">
    <header class="section-header">
      <h3>Journal de jeu</h3>
      <p class="section-subtitle">
        Dossier où Elite Dangerous écrit son journal. Il est détecté automatiquement ; indiquez-le
        seulement si la détection échoue.
      </p>
    </header>

    <p v-if="!supported" class="section-subtitle">Ce réglage n'est disponible que dans l'application de bureau.</p>

    <div v-else class="card">
      <p class="state" :class="journal.status.state">
        {{ STATE_LABELS[journal.status.state] }}
        <code v-if="journal.status.file">{{ journal.status.file }}</code>
      </p>

      <form class="folder-row" @submit.prevent="apply(folder.trim())">
        <input v-model="folder" type="text" placeholder="Chemin du dossier" aria-label="Dossier du journal" />
        <button type="button" class="outline" @click="browse">Parcourir</button>
        <button type="submit" :disabled="!canSave">Enregistrer</button>
      </form>

      <p class="mode">
        <template v-if="isCustom">
          Dossier choisi manuellement.
          <button type="button" class="link" :disabled="saving" @click="apply(null)">Revenir à la détection automatique</button>
        </template>
        <template v-else>Détection automatique.</template>
      </p>
    </div>
  </section>
</template>

<style lang="scss" scoped>
.section-header { margin-bottom: 1rem; }

.section-subtitle {
  margin: 0.25rem 0 0;
  opacity: 0.75;
  font-size: 0.9rem;
}

.card {
  padding: 1rem;
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-card-border-color);
  border-radius: var(--pico-border-radius);
}

.state {
  margin: 0 0 0.75rem;
  font-size: 0.9rem;

  &.reading { color: var(--pico-ins-color); }
  &.folder-missing { color: var(--pico-del-color); }

  code { margin-left: 0.5rem; font-size: 0.75rem; }
}

.folder-row {
  display: flex;
  gap: 0.75rem;
  margin: 0;

  input {
    flex: 1;
    min-width: 0;
    margin: 0;
    height: 2rem;
    padding: 0 0.6rem;
    font-size: 0.85rem;
  }

  button {
    width: auto;
    margin: 0;
    height: 2rem;
    padding: 0 0.9rem;
    font-size: 0.85rem;
  }
}

.mode {
  margin: 0.75rem 0 0;
  font-size: 0.8rem;
  color: var(--pico-muted-color);
}

.link {
  display: inline;
  width: auto;
  margin: 0;
  padding: 0;
  border: none;
  background: none;
  color: var(--pico-primary);
  font-size: inherit;
}

@media (max-width: 560px) {
  .folder-row { flex-wrap: wrap; }
  .folder-row input { flex: 1 1 100%; }
}
</style>
