<script setup lang="ts">
import { computed, nextTick, onMounted, ref } from 'vue'
import type { WeightLogInput } from '../types/weightLogs.types'
import { toDateTimeInput } from '../../shared/utils/dates'
import { formatMeasure, parseMeasure, WAIST_LIMITS, WEIGHT_LIMITS } from '../utils/weightLogs.utils'

// Saisie d'une pesée, commune à la page de saisie et à la fenêtre de modification.
const props = defineProps<{
  weight: number | null
  waistCm: number | null
  // Absente : la pesée est datée du moment de l'enregistrement, sauf si la date est changée.
  logDate?: string
  submitLabel: string
  busy: boolean
}>()

const emit = defineEmits<{ (e: 'submit', input: WeightLogInput): void }>()

const weightText = ref(props.weight === null ? '' : formatMeasure(props.weight))
const waistText = ref(props.waistCm === null ? '' : formatMeasure(props.waistCm))
const dateText = ref(toDateTimeInput(props.logDate ? new Date(props.logDate) : new Date()))
const dateChanged = ref(false)
const showWaist = ref(props.waistCm !== null)
const weightInput = ref<HTMLInputElement | null>(null)
const waistInput = ref<HTMLInputElement | null>(null)

const weight = computed(() => parseMeasure(weightText.value, WEIGHT_LIMITS))
const waistCm = computed(() => parseMeasure(waistText.value, WAIST_LIMITS))
const waistInvalid = computed(() => waistText.value.trim() !== '' && waistCm.value === null)
const canSubmit = computed(() => weight.value !== null && !waistInvalid.value && dateText.value !== '' && !props.busy)

onMounted(() => weightInput.value?.select())

function step(delta: number) {
  if (weight.value === null) return
  weightText.value = formatMeasure(Math.round((weight.value + delta) * 100) / 100)
}

async function openWaist() {
  showWaist.value = true
  await nextTick()
  waistInput.value?.focus()
}

function submit() {
  if (!canSubmit.value || weight.value === null) return
  emit('submit', {
    weight: weight.value,
    waistCm: waistCm.value,
    logDate: dateChanged.value ? new Date(dateText.value).toISOString() : undefined,
  })
}
</script>

<template>
  <form class="weight-form" @submit.prevent="submit">
    <div class="weight-row">
      <button type="button" class="step" aria-label="Retirer 0,1 kg" :disabled="weight === null" @click="step(-0.1)">−</button>
      <label class="weight">
        <input
          ref="weightInput"
          v-model="weightText"
          type="text"
          inputmode="decimal"
          autocomplete="off"
          aria-label="Poids en kilogrammes"
          :aria-invalid="weightText !== '' && weight === null ? 'true' : undefined"
          @focus="weightInput?.select()"
        />
        <span>kg</span>
      </label>
      <button type="button" class="step" aria-label="Ajouter 0,1 kg" :disabled="weight === null" @click="step(0.1)">+</button>
    </div>

    <label class="field">
      Date et heure
      <input v-model="dateText" type="datetime-local" @input="dateChanged = true" />
    </label>

    <label v-if="showWaist" class="field">
      Tour de taille (cm)
      <input
        ref="waistInput"
        v-model="waistText"
        type="text"
        inputmode="decimal"
        autocomplete="off"
        placeholder="Facultatif"
        :aria-invalid="waistInvalid ? 'true' : undefined"
      />
    </label>
    <button v-else type="button" class="link" @click="openWaist">
      <i class="mdi mdi-tape-measure" aria-hidden="true" /> Ajouter le tour de taille
    </button>

    <button type="submit" :disabled="!canSubmit" :aria-busy="busy">{{ submitLabel }}</button>
  </form>
</template>

<style lang="scss" scoped>
.weight-form {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
  margin: 0;

  input, button { margin: 0; }
}

.weight-row {
  display: flex;
  align-items: stretch;
  gap: 0.75rem;
}

.step {
  flex: none;
  width: 3.5rem;
  padding: 0;
  background: transparent;
  border: 1px solid var(--pico-muted-border-color);
  color: inherit;
  font-size: 1.5rem;
}

.weight {
  position: relative;
  flex: 1;
  min-width: 0;
  margin: 0;

  input {
    height: 4rem;
    padding: 0 2.75rem;
    text-align: center;
    font-size: 2rem;
    font-weight: 600;
    font-variant-numeric: tabular-nums;
    background-image: none;
  }

  span {
    position: absolute;
    top: 50%;
    right: 1rem;
    transform: translateY(-50%);
    color: var(--pico-muted-color);
  }
}

.field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin: 0;
  font-size: 0.875rem;
}

.link {
  align-self: flex-start;
  width: auto;
  padding: 0.25rem 0;
  background: transparent;
  border: 0;
  color: var(--pico-primary);
  font-size: 0.875rem;
}
</style>
