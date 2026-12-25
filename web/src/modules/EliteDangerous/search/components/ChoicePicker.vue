<script setup lang="ts">
import { computed } from 'vue'

// Plusieurs choix dans une longue liste : ceux retenus sont affichés, les autres s'ajoutent un par un.
const props = defineProps<{ label: string; choices: string[]; labelOf: (choice: string) => string; empty: string }>()
const selected = defineModel<string[]>({ required: true })

const remaining = computed(() => props.choices.filter(choice => !selected.value.includes(choice)))

function add(event: Event) {
  const select = event.target as HTMLSelectElement
  if (select.value) selected.value = [...selected.value, select.value]
  select.value = ''
}
</script>

<template>
  <div class="picker">
    <span class="label">{{ label }}</span>
    <div class="line">
      <button
        v-for="choice in selected"
        :key="choice"
        type="button"
        class="chosen"
        :title="`${choice} — retirer`"
        @click="selected = selected.filter(other => other !== choice)"
      >
        {{ labelOf(choice) }} <i class="mdi mdi-close" aria-hidden="true" />
      </button>
      <select :aria-label="`${label} : ajouter`" @change="add">
        <option value="">{{ selected.length > 0 ? 'Ajouter…' : empty }}</option>
        <option v-for="choice in remaining" :key="choice" :value="choice">{{ labelOf(choice) }}</option>
      </select>
    </div>
  </div>
</template>

<style lang="scss" scoped>
.picker { min-width: 0; }
.label { display: block; margin-bottom: 0.25rem; color: var(--pico-muted-color); font-size: 0.75rem; }
.line { display: flex; flex-wrap: wrap; align-items: center; gap: 0.3rem; }

.chosen {
  width: auto;
  margin: 0;
  padding: 0.25rem 0.5rem;
  color: var(--pico-color);
  font-size: 0.78rem;
  font-weight: 400;
  background: none;
  border: 1px solid var(--pico-primary);
  border-radius: var(--pico-border-radius);
  box-shadow: none;

  i { color: var(--pico-muted-color); }
}

select {
  width: 11rem;
  height: 2rem;
  margin: 0;
  padding-block: 0;
  padding-left: 0.6rem;
  font-size: 0.78rem;
}
</style>
