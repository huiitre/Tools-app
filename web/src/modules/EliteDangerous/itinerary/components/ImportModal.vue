<script setup lang="ts">
import { ref } from 'vue'
import { useItineraryStore } from '../store/itinerary.store'
import { ITINERARY_SOURCES } from '../types/itinerary.types'
import toast from '@/services/toast'
import { errorMessage } from '@/services/errorMessage'

const emit = defineEmits<{
  (e: 'close'): void
  (e: 'imported', ids: string[]): void
}>()

const store = useItineraryStore()

const selectedSource = ref(ITINERARY_SOURCES[0].id)
const itineraryName = ref('')
const selectedFile = ref<File | null>(null)
const loading = ref(false)

const currentSource = () => ITINERARY_SOURCES.find(s => s.id === selectedSource.value)

function onFileChange(e: Event) {
  const input = e.target as HTMLInputElement
  selectedFile.value = input.files?.[0] ?? null
  if (selectedFile.value && !itineraryName.value) {
    itineraryName.value = selectedFile.value.name.replace(/\.[^.]+$/, '')
  }
}

async function submit() {
  if (!selectedFile.value) {
    toast.warning('Sélectionnez un fichier')
    return
  }
  loading.value = true
  try {
    const formData = new FormData()
    formData.append('file', selectedFile.value)
    formData.append('source', selectedSource.value)
    if (itineraryName.value.trim()) {
      formData.append('name', itineraryName.value.trim())
    }
    const ids = await store.importItinerary(formData)
    toast.success(ids.length > 1 ? `${ids.length} itinéraires importés` : 'Itinéraire importé')
    emit('imported', ids)
  } catch (e: any) {
    toast.error(errorMessage(e, "Erreur lors de l'import"))
  } finally {
    loading.value = false
  }
}
</script>

<template>
  <div class="overlay" @click.self="emit('close')">
    <div class="modal" role="dialog" aria-modal="true" aria-label="Importer un itinéraire">
      <div class="modal-header">
        <strong>Importer un itinéraire</strong>
        <button type="button" class="close-btn" aria-label="Fermer" @click="emit('close')">
          <i class="mdi mdi-close" />
        </button>
      </div>

      <!-- Le champ natif, invisible, couvre la zone : clic, clavier et glisser-déposer restent ceux du navigateur. -->
      <div class="file-zone" :class="{ filled: selectedFile }">
        <i class="mdi" :class="selectedFile ? 'mdi-file-check-outline' : 'mdi-tray-arrow-up'" aria-hidden="true" />
        <span class="file-name">{{ selectedFile?.name ?? 'Choisir ou glisser un fichier' }}</span>
        <span class="hint">{{ selectedFile ? 'Changer' : currentSource()?.accept }}</span>
        <input type="file" aria-label="Fichier de l'itinéraire" :accept="currentSource()?.accept" @change="onFileChange" />
      </div>

      <div class="fields">
        <label>
          Nom
          <input v-model="itineraryName" type="text" placeholder="Nom du fichier par défaut" />
        </label>

        <label>
          Source
          <select v-model="selectedSource">
            <option v-for="s in ITINERARY_SOURCES" :key="s.id" :value="s.id">{{ s.label }}</option>
          </select>
        </label>
      </div>

      <div class="modal-footer">
        <button type="button" class="btn-cancel" @click="emit('close')" :disabled="loading">Annuler</button>
        <button
          type="button"
          @click="submit"
          :aria-busy="loading"
          :disabled="!selectedFile || loading"
        >
          Importer
        </button>
      </div>
    </div>
  </div>
</template>

<style lang="scss" scoped>
.overlay {
  position: fixed;
  inset: 0;
  z-index: 1000;
  display: grid;
  place-items: center;
  padding: 1rem;
  background: rgb(0 0 0 / 58%);
  backdrop-filter: blur(3px);
}

.modal {
  display: flex;
  flex-direction: column;
  gap: 0.85rem;
  width: min(420px, 100%);
  padding: 1rem;
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-muted-border-color);
  border-radius: 12px;
  box-shadow: 0 18px 50px rgb(0 0 0 / 42%);
}

.modal-header {
  display: flex;
  align-items: center;
  justify-content: space-between;

  strong { font-size: 0.9rem; }
}

.close-btn {
  display: grid;
  place-items: center;
  width: 1.75rem;
  height: 1.75rem;
  margin: 0;
  padding: 0;
  border: 0;
  background: transparent;
  color: var(--pico-muted-color);
  font-size: 1rem;

  &:hover { color: var(--pico-color); }
}

.file-zone {
  position: relative;
  display: flex;
  align-items: center;
  gap: 0.55rem;
  padding: 0.6rem 0.75rem;
  border: 1px dashed var(--pico-form-element-border-color);
  border-radius: var(--pico-border-radius);
  color: var(--pico-muted-color);
  font-size: 0.78rem;
  transition: border-color 0.15s, background-color 0.15s;

  &:hover,
  &:focus-within {
    border-color: var(--pico-primary);
    background: color-mix(in srgb, var(--pico-primary) 6%, transparent);
  }

  &.filled {
    border-style: solid;
    .file-name { color: var(--pico-color); }
  }

  .mdi { color: var(--pico-primary); font-size: 1.1rem; }

  input {
    position: absolute;
    inset: 0;
    width: 100%;
    height: 100%;
    margin: 0;
    padding: 0;
    opacity: 0;
    cursor: pointer;

    &::file-selector-button { cursor: pointer; }
  }
}

.file-name {
  flex: 1;
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.hint { font-size: 0.7rem; }

.fields {
  display: grid;
  grid-template-columns: minmax(0, 1fr) 7.5rem;
  gap: 0.6rem;

  label {
    margin: 0;
    color: var(--pico-muted-color);
    font-size: 0.72rem;
  }

  input,
  select {
    height: 2rem;
    margin: 0.25rem 0 0;
    padding-block: 0;
    padding-left: 0.6rem;
    font-size: 0.78rem;
  }
}

.modal-footer {
  display: flex;
  justify-content: flex-end;
  gap: 0.5rem;

  button {
    width: auto;
    margin: 0;
    padding: 0.35rem 0.9rem;
    font-size: 0.78rem;
  }
}

.btn-cancel {
  border-color: var(--pico-muted-border-color);
  background: transparent;
  color: var(--pico-muted-color);

  &:hover:not(:disabled) { color: var(--pico-color); }
}
</style>
