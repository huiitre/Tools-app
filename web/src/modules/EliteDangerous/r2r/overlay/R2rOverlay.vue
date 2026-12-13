<script setup lang="ts">
import { ref } from 'vue'
import { useOverlayContent } from '@/modules/Core/Overlay/composables/useOverlayContent'
import type { R2rStepSystem } from '../types/r2r.types'
import { bodyShortName } from '../utils/r2rRoute'

const props = defineProps<{
  systemIndex: number
  systemCount: number
  system: R2rStepSystem | null
}>()

const COPIED_FEEDBACK_MS = 1200

const { emit, copy } = useOverlayContent()
const copied = ref(false)
let copiedTimer: ReturnType<typeof setTimeout> | null = null

function copySystemName(name: string) {
  copy(name)
  copied.value = true
  if (copiedTimer) clearTimeout(copiedTimer)
  copiedTimer = setTimeout(() => { copied.value = false }, COPIED_FEEDBACK_MS)
}

function toggleBody(bodyId: number, checked: boolean) {
  emit('toggle-body', { systemIndex: props.systemIndex, bodyId, checked })
}

function completeSystem() {
  emit('complete-system', { systemIndex: props.systemIndex })
}

function formatDistance(ls: number): string {
  return `${Math.round(ls).toLocaleString('fr-FR')} ls`
}
</script>

<template>
  <div v-if="system" class="r2r-overlay">
    <div class="system">
      <button class="system-name" title="Copier le nom du système" @click="copySystemName(system.name)">{{ system.name }}</button>
      <span v-if="copied" class="copied">Copié</span>
      <span class="system-meta">{{ systemIndex + 1 }} / {{ systemCount }} · {{ system.jumps }} saut{{ system.jumps > 1 ? 's' : '' }}</span>
    </div>

    <label v-for="body in system.bodies" :key="body.id64" class="body" :class="{ done: body.done }">
      <input
        type="checkbox"
        :checked="body.done"
        @change="toggleBody(body.id64, ($event.target as HTMLInputElement).checked)"
      />
      <span class="body-label">{{ bodyShortName(system.name, body.name) }}</span>
      <span v-if="body.subtype" class="body-subtype">{{ body.subtype }}</span>
      <span class="body-distance">{{ formatDistance(body.distance) }}</span>
    </label>

    <button class="complete" @click="completeSystem">Système terminé</button>
  </div>
  <div v-else class="r2r-overlay finished">Route terminée</div>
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
  margin-bottom: 4px;
}

.system-name {
  margin: 0;
  padding: 0;
  width: auto;
  background: none;
  border: none;
  color: #f0a040;
  font: inherit;
  font-weight: 600;
  cursor: copy;

  &:hover { text-decoration: underline; }
}

.copied { color: #3ecf8e; font-size: 12px; }
.system-meta { margin-left: auto; color: #999; font-size: 12px; }

.body {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  margin: 0;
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
.body-distance { margin-left: auto; color: #999; font-size: 12px; }

.complete {
  align-self: flex-end;
  margin: 6px 0 0;
  padding: 2px 10px;
  width: auto;
  background: #222;
  border: 1px solid #666;
  border-radius: 4px;
  color: inherit;
  font-size: 12px;
  cursor: pointer;
}

.finished { color: #3ecf8e; }
</style>
