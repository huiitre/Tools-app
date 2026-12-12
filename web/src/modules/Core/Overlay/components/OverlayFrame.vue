<script setup lang="ts">
defineProps<{
  title?: string
  closable?: boolean
  borderColor?: string
}>()

const emit = defineEmits<{ (e: 'close'): void }>()
</script>

<template>
  <div
    class="overlay-frame"
    :class="{ bordered: !!borderColor }"
    :style="borderColor ? { '--overlay-accent': borderColor } : undefined"
  >
    <div v-if="title || closable" class="overlay-header">
      <span v-if="title" class="overlay-title">{{ title }}</span>
      <button v-if="closable" class="overlay-close" title="Fermer" @click="emit('close')">✕</button>
    </div>
    <div class="overlay-content">
      <slot />
    </div>
  </div>
</template>

<style lang="scss" scoped>
.overlay-frame {
  --overlay-accent: #c87820;
  display: inline-block;
  white-space: nowrap;
  min-width: 200px;
  background: rgba(15, 18, 24, 0.85);
  color: #eee;
  font: 13px/1.4 Inter, sans-serif;
  border-radius: 6px;
  overflow: hidden;

  &.bordered { border: 2px solid var(--overlay-accent); }
}

.overlay-header {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  padding: 4px 8px;
  background: color-mix(in srgb, var(--overlay-accent) 85%, transparent);
  color: #111;
  font-weight: 600;
}

.overlay-title { flex: 1; }

.overlay-close {
  margin: 0 0 0 auto;
  padding: 0 4px;
  width: auto;
  background: none;
  border: none;
  color: inherit;
  font-size: 13px;
  line-height: 1;
  cursor: pointer;
}

.overlay-content { padding: 8px; }
</style>
