<script setup lang="ts">
import { computed } from 'vue'
import type { ItinerarySystem } from '../types/itinerary.types'
import { copyText } from '../utils/itineraryClipboard'
import { formatCr, formatLightYears } from '../utils/itineraryFormat'
import { systemValue } from '../utils/itineraryStats'
import StepBodies from './StepBodies.vue'
import StepTrade from './StepTrade.vue'
import StepEngineer from './StepEngineer.vue'

const props = defineProps<{
  system: ItinerarySystem
  systemIndex: number
  currentSystemIndex: number
  currentBodiesDone: number[]
  isExobio: boolean
}>()

const emit = defineEmits<{
  (e: 'body-toggle', bodyId: number, checked: boolean): void
  (e: 'system-done'): void
  (e: 'revert-to'): void
}>()

const isDone    = computed(() => props.systemIndex < props.currentSystemIndex)
const isCurrent = computed(() => props.systemIndex === props.currentSystemIndex)
const doneBodies = computed(() => {
  if (isDone.value) return props.system.bodies.map(body => body.id64)
  return isCurrent.value ? props.currentBodiesDone : []
})
</script>

<template>
  <div class="system-card" :class="{ done: isDone, current: isCurrent }">

    <div class="system-header">
      <!-- Checkbox / état -->
      <div class="check-cell" @click.stop>
        <input
          type="checkbox"
          class="sys-check"
          :checked="isDone"
          :title="isDone ? 'Cliquer pour revenir à ce système' : 'Marquer le système comme terminé'"
          @change="isDone ? emit('revert-to') : emit('system-done')"
        />
      </div>

      <span class="sys-index">#{{ systemIndex + 1 }}</span>

      <span
        class="sys-name copyable"
        :title="'Cliquer pour copier : ' + system.name"
        @click.stop="copyText(system.name)"
      >{{ system.name }}</span>

      <div class="sys-meta">
        <span v-if="system.travel?.neutron" class="badge-travel neutron">Étoile à neutrons</span>
        <span v-if="system.travel?.refuel" class="badge-travel refuel">Plein à faire</span>
        <span v-if="system.bodies.length" class="badge-bodies">{{ system.bodies.length }} corps</span>
        <span v-if="system.distance" class="badge-jumps">{{ formatLightYears(system.distance) }}</span>
        <span v-if="system.jumps" class="badge-jumps">{{ system.jumps }} saut{{ system.jumps > 1 ? 's' : '' }}</span>
        <span v-if="system.bodies.length" class="sys-value">{{ formatCr(systemValue(system, isExobio)) }}</span>
      </div>
    </div>

    <StepBodies
      v-if="system.bodies.length"
      :bodies="system.bodies"
      :done-ids="doneBodies"
      :editable="isCurrent"
      :show-species="isExobio"
      @toggle="(bodyId, checked) => emit('body-toggle', bodyId, checked)"
    />
    <StepTrade v-if="system.trade" :trade="system.trade" />
    <StepEngineer v-if="system.engineer" :engineer="system.engineer" />

  </div>
</template>

<style lang="scss" scoped>
.system-card {
  // Item d'une colonne flex : sans cela, la carte se laisse comprimer par le conteneur.
  flex-shrink: 0;
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-card-border-color);
  border-radius: var(--pico-border-radius);
  overflow: hidden;
  transition: border-color 0.15s, opacity 0.15s, box-shadow 0.15s;
  box-shadow: 0 1px 3px rgba(0, 0, 0, 0.08);

  &:hover {
    border-color: var(--pico-primary-focus);
    box-shadow: 0 2px 8px rgba(0, 0, 0, 0.14);
  }
  &.done  { opacity: 0.45; &:hover { opacity: 1; } }
  &.current {
    border-color: var(--pico-primary);
    box-shadow: 0 0 0 2px color-mix(in srgb, var(--pico-primary) 20%, transparent);
  }
}

/* ── HEADER ─── */
.system-header {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  padding: 0.55rem 0.9rem;
  cursor: pointer;
  user-select: none;
  background: var(--pico-card-sectioning-background-color);
}

.check-cell {
  width: 18px;
  height: 18px;
  flex-shrink: 0;
  display: flex;
  align-items: center;
  justify-content: center;
}

.sys-check {
  width: 15px;
  height: 15px;
  margin: 0;
  cursor: pointer;
  flex-shrink: 0;
  align-self: center;
}

.done-mark {
  font-size: 0.75rem;
  color: var(--pico-primary);
  font-weight: 700;
  line-height: 1;
}

.future-mark {
  display: inline-block;
  width: 15px;
  height: 15px;
}

.sys-index {
  width: 2.2rem;
  text-align: right;
  font-size: 0.72rem;
  color: var(--pico-muted-color);
  flex-shrink: 0;
}

.sys-name {
  flex: 1;
  font-size: 0.88rem;
  font-weight: 600;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
  min-width: 0;
}

.copyable {
  cursor: pointer;
  transition: color 0.15s;
  &:hover { color: var(--pico-primary); }
}

.sys-meta {
  display: flex;
  align-items: center;
  gap: 0.6rem;
  flex-shrink: 0;
}

.badge-bodies {
  font-size: 0.7rem;
  padding: 0.15rem 0.5rem;
  border-radius: 0.75rem;
  background: rgba(62, 166, 224, 0.1);
  color: #3ea6e0;
  border: 1px solid rgba(62, 166, 224, 0.2);
}

.badge-travel {
  font-size: 0.7rem;
  padding: 0.15rem 0.5rem;
  border-radius: 0.75rem;
  border: 1px solid currentColor;

  &.neutron { color: #3ea6e0; }
  &.refuel  { color: #c87820; }
}

.badge-jumps {
  font-size: 0.7rem;
  padding: 0.15rem 0.5rem;
  border-radius: 0.75rem;
  color: var(--pico-muted-color);
  border: 1px solid var(--pico-muted-border-color);
}

.sys-value {
  font-size: 0.82rem;
  font-weight: 700;
  color: var(--pico-primary);
}
</style>
