<script setup lang="ts">
defineProps<{
  title?: string
  closable?: boolean
  lockable?: boolean
  locked?: boolean
  borderColor?: string
  titleColor?: string
  // Remplit la fenêtre (taille choisie à la main) ; le contenu défile.
  filled?: boolean
}>()

const emit = defineEmits<{
  (e: 'close'): void
  (e: 'toggle-lock'): void
}>()
</script>

<template>
  <div
    class="overlay-frame"
    :class="{ bordered: !!borderColor, filled, bare: !title }"
    :style="{ '--overlay-accent': borderColor || undefined, '--overlay-title-color': titleColor || undefined }"
  >
    <!-- Sans titre : pas de bandeau, les boutons flottent en haut à droite du contenu. -->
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
  --overlay-title-color: #111;
  display: inline-block;
  white-space: nowrap;
  min-width: 200px;
  background: rgba(15, 18, 24, 0.85);
  color: #eee;
  font: 13px/1.4 Inter, sans-serif;
  border-radius: 6px;
  overflow: hidden;

  &.bordered { border: 2px solid var(--overlay-accent); }

  &.filled {
    display: flex;
    flex-direction: column;
    box-sizing: border-box;
    width: 100%;
    height: 100%;
    min-width: 0;

    .overlay-content {
      flex: 1;
      min-height: 0;
      overflow: auto;
    }
  }
}

.overlay-header {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  padding: 4px 8px;
  background: color-mix(in srgb, var(--overlay-accent) 85%, transparent);
  color: var(--overlay-title-color);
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

.overlay-frame.bare {
  position: relative;

  .overlay-header {
    position: absolute;
    top: 2px;
    right: 4px;
    z-index: 1;
    padding: 0;
    background: none;
    color: inherit;
    opacity: 0.6;

    &:hover { opacity: 1; }
  }

  // Place des boutons sur la première ligne du contenu.
  .overlay-content { padding-right: 3rem; }
}
</style>
