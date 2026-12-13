<script setup lang="ts">
import { ref } from 'vue'
import { useOverlayContent } from '@/modules/Core/Overlay/composables/useOverlayContent'
import type { R2rTrackedNext, R2rTrackedSystem } from '../types/r2r.types'
import { bodyShortName } from '../utils/r2rRoute'

const props = defineProps<{
  stepIndex: number
  stepCount: number
  previous: string | null
  current: R2rTrackedSystem | null
  next: R2rTrackedNext | null
}>()

const COPIED_FEEDBACK_MS = 1200

const { emit, copy } = useOverlayContent()
const copiedName = ref<string | null>(null)
let copiedTimer: ReturnType<typeof setTimeout> | null = null

function copyName(name: string) {
  copy(name)
  copiedName.value = name
  if (copiedTimer) clearTimeout(copiedTimer)
  copiedTimer = setTimeout(() => { copiedName.value = null }, COPIED_FEEDBACK_MS)
}

function toggleBody(bodyId: number, checked: boolean) {
  emit('toggle-body', { stepIndex: props.stepIndex, bodyId, checked })
}

function formatDistance(ls: number): string {
  return `${Math.round(ls).toLocaleString('fr-FR')} ls`
}
</script>

<template>
  <div class="r2r-overlay">
    <div v-if="previous" class="system previous">
      <button class="system-name" title="Copier le nom du système" @click="copyName(previous)">{{ previous }}</button>
      <span class="tag">{{ copiedName === previous ? 'Copié' : 'Précédent' }}</span>
    </div>

    <div class="system current">
      <button v-if="current" class="system-name" title="Copier le nom du système" @click="copyName(current.name)">{{ current.name }}</button>
      <span v-else class="unknown">Position inconnue</span>
      <span class="tag">{{ current && copiedName === current.name ? 'Copié' : 'Actuel' }}</span>
    </div>

    <template v-if="current">
      <div v-if="!current.onRoute" class="off-route">Hors itinéraire</div>
      <label v-for="body in current.bodies" :key="body.id64" class="body" :class="{ done: body.done }">
        <input
          type="checkbox"
          :checked="body.done"
          :disabled="!current.editable"
          @change="toggleBody(body.id64, ($event.target as HTMLInputElement).checked)"
        />
        <span class="body-label">{{ bodyShortName(current.name, body.name) }}</span>
        <span v-if="body.subtype" class="body-subtype">{{ body.subtype }}</span>
        <span class="body-distance">{{ formatDistance(body.distance) }}</span>
      </label>
    </template>

    <div class="system next">
      <button v-if="next" class="system-name" title="Copier le nom du système" @click="copyName(next.name)">{{ next.name }}</button>
      <span v-else class="finished">Fin de la route</span>
      <span class="tag">{{ next && copiedName === next.name ? 'Copié' : 'Suivant' }}</span>
    </div>

    <div class="progress">
      {{ Math.min(stepIndex, stepCount) }} / {{ stepCount }}<template v-if="next?.jumps"> · {{ next.jumps }} saut{{ next.jumps > 1 ? 's' : '' }}</template>
    </div>
  </div>
</template>

<style lang="scss" scoped>
.r2r-overlay {
  display: flex;
  flex-direction: column;
  gap: 3px;
  min-width: 260px;
}

.system {
  display: flex;
  align-items: baseline;
  gap: 0.75rem;
}

.system-name {
  margin: 0;
  padding: 0;
  width: auto;
  background: none;
  border: none;
  color: inherit;
  font: inherit;
  cursor: copy;

  &:hover { text-decoration: underline; }
}

.tag {
  margin-left: auto;
  color: #999;
  font-size: 11px;
}

.previous {
  opacity: 0.6;

  .system-name { text-decoration: line-through; }
}

.current {
  .tag { color: #3ecf8e; }
  .system-name { color: #f0a040; font-weight: 600; }
}

.next {
  margin-top: 3px;

  .system-name { font-weight: 600; }
}

.unknown { color: #999; font-style: italic; }
.off-route { color: #999; font-size: 12px; }
.finished { color: #3ecf8e; }

.body {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  margin: 0;
  width: auto;
  color: inherit;
  cursor: pointer;

  &.done { opacity: 0.45; text-decoration: line-through; }
}

.body input {
  margin: 0;
  width: 14px;
  height: 14px;
  cursor: pointer;
}

.body-label { font-weight: 600; }
.body-subtype { color: #aaa; font-size: 12px; }
.body-distance { color: #999; font-size: 12px; }

.progress { color: #777; font-size: 11px; }
</style>
