<script setup lang="ts">
defineProps<{
  title?: string
  closable?: boolean
  lockable?: boolean
  locked?: boolean
  borderColor?: string
}>()

const emit = defineEmits<{
  (e: 'close'): void
  (e: 'toggle-lock'): void
}>()
</script>

<template>
  <div
    class="overlay-frame"
    :class="{ bordered: !!borderColor }"
    :style="borderColor ? { '--overlay-accent': borderColor } : undefined"
  >
    <div v-if="title || closable || lockable" class="overlay-header">
      <span v-if="title" class="overlay-title">{{ title }}</span>
      <span class="overlay-buttons">
        <button
          v-if="lockable"
          class="overlay-button"
          :title="locked ? 'Déverrouiller la position' : 'Verrouiller la position'"
          @click="emit('toggle-lock')"
        >
          <i class="mdi" :class="locked ? 'mdi-lock-outline' : 'mdi-lock-open-variant-outline'" />
        </button>
        <button v-if="closable" class="overlay-button" title="Fermer" @click="emit('close')">✕</button>
      </span>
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

.overlay-title {
  // Largeur nulle au départ : un titre long se coupe au lieu d'élargir l'overlay.
  flex: 1 1 0;
  width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
}

.overlay-buttons {
  display: flex;
  gap: 2px;
  margin-left: auto;
}

.overlay-button {
  margin: 0;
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
