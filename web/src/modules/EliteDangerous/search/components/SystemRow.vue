<script setup lang="ts">
import { copyText } from '@/modules/EliteDangerous/itinerary/utils/itineraryClipboard'
import { useVisitsStore } from '../store/visits.store'
import type { ResultSystem } from '../types/search.types'

// Ligne d'un système, commune à toutes les recherches ; le détail propre à chacune vient dessous.
defineProps<{ system: ResultSystem; checked: boolean; partly?: boolean }>()
const emit = defineEmits<{ choose: [chosen: boolean] }>()
const visits = useVisitsStore()
</script>

<template>
  <li class="system">
    <div class="head">
      <label>
        <input type="checkbox" :checked="checked" :indeterminate="partly" @change="emit('choose', ($event.target as HTMLInputElement).checked)">
        <span class="name">{{ system.name }}</span>
      </label>
      <button type="button" class="icon-button" title="Copier le nom du système" @click="copyText(system.name)">
        <i class="mdi mdi-content-copy" aria-hidden="true" />
      </button>
      <span v-if="visits.hasVisited(system.id64)" class="lacking"><i class="mdi mdi-map-marker-check-outline" aria-hidden="true" /> déjà visité</span>
      <span class="distance">{{ system.distance.toLocaleString('fr-FR', { maximumFractionDigits: 1 }) }} al</span>
    </div>
    <slot />
  </li>
</template>

<style lang="scss" scoped>
@use '../../engineering/components/engineering.scss';

.system {
  margin: 0;
  padding: 0.45rem 0;
  font-size: 0.82rem;
  list-style: none;
  border-top: 1px solid var(--pico-muted-border-color);
}

label { margin: 0; font-size: inherit; }
input[type='checkbox'] { width: 1rem; height: 1rem; margin: 0 0.5rem 0 0; }
.head { display: flex; align-items: center; gap: 0.5rem; }
.head label { display: flex; align-items: center; }
.name { font-weight: 600; }
.distance { margin-left: auto; color: var(--pico-muted-color); font-variant-numeric: tabular-nums; }
</style>
