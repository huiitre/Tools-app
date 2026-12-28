<script setup lang="ts">
import { computed, reactive, ref } from 'vue'
import BaseModal from '@/components/ui/BaseModal.vue'
import { useBourseStore } from '../store/bourse.store'
import { importStatement, mapLabel, previewImport } from '../fetch/bourse.fetch'
import type { Account, ImportPreview } from '../types/bourse.types'
import { formatDate } from '../utils/bourseFormat'
import toast from '@/services/toast'
import { errorMessage } from '@/services/errorMessage'

const props = defineProps<{ account: Account }>()
const emit = defineEmits<{ (e: 'close'): void }>()
const store = useBourseStore()

const file = ref<File | null>(null)
const preview = ref<ImportPreview | null>(null)
const isins = reactive<Record<string, string>>({})
const busy = ref(false)
const error = ref<string | null>(null)

const unmapped = computed(() => preview.value?.labels.filter(l => l.instrumentId === null) ?? [])
const canImport = computed(() => !!preview.value && unmapped.value.length === 0 && preview.value.linesToAdd > 0 && !busy.value)

async function run(action: () => Promise<void>) {
  busy.value = true
  error.value = null
  try {
    await action()
  } catch (e: any) {
    error.value = errorMessage(e, 'Erreur inattendue')
  } finally {
    busy.value = false
  }
}

function onFileChange(event: Event) {
  file.value = (event.target as HTMLInputElement).files?.[0] ?? null
  preview.value = null
  if (file.value) run(refreshPreview)
}

async function refreshPreview() {
  if (file.value) preview.value = await previewImport(props.account.id, file.value)
}

function mapOne(label: string) {
  const isin = (isins[label] ?? '').trim()
  if (!isin) return
  run(async () => {
    await mapLabel(props.account.broker, label, isin)
    await refreshPreview()
    await store.reloadInstruments()
  })
}

function submit() {
  if (!canImport.value || !file.value) return
  const selected = file.value
  run(async () => {
    const result = await importStatement(props.account.id, selected)
    toast.success(`${result.linesAdded} opération(s) importée(s)`)
    await store.loadSummary()
    emit('close')
  })
}
</script>

<template>
  <BaseModal title="Importer un relevé" wide :locked="busy" @close="emit('close')">
    <p class="hint">
      Fortuneo : PEA → « Historique des opérations » → télécharger. Le zip ou le CSV qu'il contient sont acceptés.
      Les lignes déjà importées sont ignorées.
    </p>
    <label>
      Fichier
      <input type="file" accept=".zip,.csv" :disabled="busy" @change="onFileChange" />
    </label>

    <div v-if="preview" class="preview">
      <p>
        Du <strong>{{ formatDate(preview.periodFrom) }}</strong> au <strong>{{ formatDate(preview.periodTo) }}</strong> :
        {{ preview.linesRead }} ligne(s), <strong>{{ preview.linesToAdd }}</strong> nouvelle(s),
        {{ preview.linesAlreadyImported }} déjà importée(s).
      </p>

      <ul class="labels">
        <li v-for="l in preview.labels" :key="l.label">
          <div class="label-name">
            <span>{{ l.label }}</span>
            <small>{{ l.lines }} ligne(s)</small>
          </div>
          <div v-if="l.instrumentId" class="mapped">
            <i class="mdi mdi-check-circle" aria-hidden="true" /> {{ l.instrumentName }} <small>{{ l.isin }}</small>
          </div>
          <div v-else class="mapping">
            <input
              v-model="isins[l.label]"
              type="text"
              maxlength="12"
              placeholder="ISIN, ex. IE0002XZSHO1"
              :aria-label="`ISIN de ${l.label}`"
              @keydown.enter="mapOne(l.label)"
            />
            <button type="button" :disabled="busy || !isins[l.label]" @click="mapOne(l.label)">Rattacher</button>
          </div>
        </li>
      </ul>
      <p v-if="unmapped.length" class="hint">
        Chaque titre doit être rattaché à son ISIN (une seule fois, retenu pour les imports suivants).
      </p>
    </div>

    <template #footer>
      <span v-if="error" class="error" role="alert">{{ error }}</span>
      <button class="secondary" type="button" :disabled="busy" @click="emit('close')">Annuler</button>
      <button type="button" :aria-busy="busy" :disabled="!canImport" @click="submit">
        Importer{{ preview?.linesToAdd ? ` ${preview.linesToAdd} ligne(s)` : '' }}
      </button>
    </template>
  </BaseModal>
</template>

<style lang="scss" scoped>
.hint { margin: 0; font-size: 0.8rem; color: var(--pico-muted-color); }
.error { margin-right: auto; font-size: 0.85rem; color: var(--pico-del-color); }
.preview p { margin: 0 0 0.5rem; font-size: 0.9rem; }

.labels {
  list-style: none;
  margin: 0;
  padding: 0;
  display: flex;
  flex-direction: column;
  gap: 0.5rem;

  li {
    list-style: none;
    display: flex;
    flex-direction: column;
    gap: 0.35rem;
    padding: 0.6rem 0.75rem;
    border: 1px solid var(--pico-muted-border-color);
    border-radius: var(--pico-border-radius);
  }
}

.label-name {
  display: flex;
  justify-content: space-between;
  gap: 0.5rem;
  font-weight: 600;
  font-size: 0.9rem;
  small { font-weight: 400; color: var(--pico-muted-color); }
}

.mapped {
  font-size: 0.85rem;
  color: var(--pico-ins-color);
  small { color: var(--pico-muted-color); }
}

.mapping {
  display: flex;
  gap: 0.5rem;
  input { margin: 0; height: 2.2rem; padding: 0 0.6rem; text-transform: uppercase; }
  button { margin: 0; width: auto; height: 2.2rem; padding: 0 0.8rem; }
}
</style>
