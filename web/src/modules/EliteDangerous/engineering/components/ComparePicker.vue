<script setup lang="ts">
import { computed, ref } from 'vue'
import type { ComparedShip } from '../store/shipComparison.store'
import DialogFrame from './DialogFrame.vue'
import ShipButton from './ShipButton.vue'

export interface CompareChoice {
  ship: ComparedShip
  label: string
  detail: string
}

// Choix d'un vaisseau à comparer, rangés par origine.
const props = defineProps<{ choices: CompareChoice[] }>()
const emit = defineEmits<{ pick: [ship: ComparedShip]; close: [] }>()

const SOURCES = [
  { kind: 'fleet', label: 'Mes vaisseaux' },
  { kind: 'builds', label: 'Mes projets' },
  { kind: 'game', label: 'Vaisseaux d\'usine' },
]

const search = ref('')
const groups = computed(() => {
  const wanted = search.value.trim().toLowerCase()
  return SOURCES
    .map(source => ({
      ...source,
      choices: props.choices.filter(({ ship, label, detail }) => ship.kind === source.kind && `${label} ${detail}`.toLowerCase().includes(wanted)),
    }))
    .filter(group => group.choices.length > 0)
})
</script>

<template>
  <DialogFrame label="Choisir un vaisseau à comparer" eyebrow="Comparer" title="Choisir un vaisseau" fixed-height @close="emit('close')">
    <div class="content">
      <input v-model="search" type="search" placeholder="Chercher" aria-label="Chercher un vaisseau">
      <p v-if="groups.length === 0" class="none">Aucun vaisseau de ce nom.</p>
      <section v-for="group in groups" :key="group.kind">
        <h5>{{ group.label }}</h5>
        <div class="choices">
          <ShipButton
            v-for="choice in group.choices"
            :key="choice.ship.id"
            :label="choice.label"
            :detail="choice.detail"
            :active="false"
            @click="emit('pick', choice.ship)"
          />
        </div>
      </section>
    </div>
  </DialogFrame>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

.content { flex: 1; min-height: 0; padding: 0.8rem 1rem; overflow-y: auto; }
input { height: 1.9rem; margin: 0 0 0.8rem; padding-block: 0.2rem; font-size: 0.82rem; }
section { margin-bottom: 0.9rem; }
.choices { display: grid; grid-template-columns: repeat(auto-fill, minmax(12rem, 1fr)); gap: 0.1rem 0.5rem; }
.none { margin: 0; color: var(--pico-muted-color); font-size: 0.8rem; }
</style>
