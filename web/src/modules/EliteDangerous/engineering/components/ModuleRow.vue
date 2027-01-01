<script setup lang="ts">
import { useEngineeringPlanStore } from '../store/engineeringPlan.store'
import { improvementLabel, slotLabel } from '../utils/engineeringLabels'
import GradeLevel from './GradeLevel.vue'

// Emplacement d'un vaisseau : son module, l'amélioration posée ou voulue et son grade. name null : emplacement vide. slotSize : plus grand module accepté.
// target : type du module, dont dépend le nom de l'amélioration.
defineProps<{
  slotName: string
  slotSize?: number
  name: string | null
  englishName: string | null
  size: string | null
  target: string | null
  blueprint: string | null
  experimental: string | null
  grade: number | null
  quality: number
  wished?: boolean
}>()

const store = useEngineeringPlanStore()
</script>

<template>
  <button type="button" class="module">
    <span class="slot">{{ slotLabel(slotName, slotSize) }}</span>
    <span v-if="name" class="name" :title="englishName ?? undefined">{{ name }} <small v-if="size">{{ size }}</small></span>
    <span v-else class="name vacant">Vide</span>
    <span class="engineering">
      <template v-if="blueprint || experimental">
        <span v-if="blueprint" :title="blueprint">{{ improvementLabel(store.blueprints, target, blueprint) }}</span>
        <small v-if="experimental" class="experimental" :title="experimental">+ {{ improvementLabel(store.blueprints, target, experimental) }}</small>
      </template>
    </span>
    <GradeLevel v-if="grade" :level="grade" :quality="quality" />
    <span v-else />
    <i v-if="wished" class="mdi mdi-star wished" title="Dans la wishlist" />
  </button>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

.module {
  display: grid;
  grid-template-columns: 9rem minmax(0, 1.1fr) minmax(0, 1.2fr) 4rem 1rem;
  align-items: baseline;
  gap: 0.75rem;
  width: 100%;
  margin: 0;
  padding: 0.25rem 0.4rem;
  color: var(--pico-color);
  font-size: 0.82rem;
  font-weight: 400;
  text-align: left;
  background: none;
  border: none;
  border-top: 1px solid var(--pico-muted-border-color);
  border-radius: 0;
  box-shadow: none;

  &:not(:disabled):hover,
  &:not(:disabled):focus-visible { background: color-mix(in srgb, var(--pico-muted-color) 12%, transparent); }

  &:disabled { opacity: 1; cursor: default; }

  @media (max-width: 760px) {
    grid-template-columns: minmax(0, 1fr) auto 1rem;
    row-gap: 0;

    .slot { grid-column: 1 / -1; }
    .engineering { grid-row: 3; grid-column: 1 / -1; }
  }
}

// Colonne étroite : l'amélioration passe sous le module.
@media (min-width: 761px) {
  @container module-group (max-width: 38rem) {
    .module { grid-template-columns: 8.5rem minmax(0, 1fr) auto 1rem; gap: 0 0.6rem; }
    .engineering { grid-row: 2; grid-column: 2 / -1; font-size: 0.75rem; }
    .name:has(+ .engineering:empty) { grid-column: auto; }
  }
}

.slot { color: var(--pico-muted-color); font-size: 0.75rem; }
.name, .engineering { overflow-wrap: anywhere; }
.name:has(+ .engineering:empty) { grid-column: span 2; }
.engineering:empty { display: none; }
@media (max-width: 760px) { .name:has(+ .engineering:empty) { grid-column: auto; } }
.name small { color: var(--pico-muted-color); font-size: 0.75rem; }
.experimental { margin-left: 0.25rem; font-size: 0.75rem; }
.vacant { color: var(--pico-muted-color); opacity: 0.7; }
.wished { color: #f5a623; font-size: 0.85rem; }
</style>
