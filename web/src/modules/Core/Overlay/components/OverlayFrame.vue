<script setup lang="ts">
import { useEnv } from '@/composables/useEnv'

defineProps<{
  title?: string
  closable?: boolean
  lockable?: boolean
  locked?: boolean
  borderColor?: string
  titleColor?: string
  // Remplit la fenêtre (taille choisie à la main) ; le contenu défile.
  filled?: boolean
  // Collé à un autre overlay : prend la largeur donnée, défile au-delà de cette hauteur.
  maxHeight?: string
}>()

const emit = defineEmits<{
  (e: 'close'): void
  (e: 'toggle-lock'): void
  (e: 'show-tools'): void
}>()

// Icône de l'application : chemin relatif dans Electron (fichiers locaux), absolu sur le web.
const appIcon = `${useEnv().isElectron ? '.' : ''}/pwa-192x192.png`
</script>

<template>
  <div
    class="overlay-frame"
    :class="{ bordered: !!borderColor, filled, docked: !!maxHeight, bare: !title }"
    :style="{ '--overlay-accent': borderColor || undefined, '--overlay-title-color': titleColor || undefined, maxHeight }"
  >
    <!-- Sans titre : bandeau transparent, icône à gauche et boutons à droite. -->
    <button class="overlay-app" title="Afficher Tools" @click="emit('show-tools')">
      <img :src="appIcon" alt="Tools">
    </button>
    <div class="overlay-header">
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

  // Sans contour, le bandeau reste sur le fond sombre de l'overlay.
  &:not(.bordered) .overlay-header { background: none; color: inherit; }

  &.docked {
    display: flex;
    flex-direction: column;
    box-sizing: border-box;

    .overlay-header { flex: none; }
    .overlay-content { display: flex; flex-direction: column; min-height: 0; overflow: auto; }
  }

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

.overlay-app {
  margin: 0;
  padding: 0;
  width: auto;
  background: none;
  border: none;
  line-height: 0;
  cursor: pointer;
  opacity: 0.75;

  &:hover { opacity: 1; }

  img { width: 16px; height: 16px; border-radius: 3px; }
}

// L'icône précède le titre, dans le bandeau.
.overlay-frame {
  position: relative;

  .overlay-app {
    position: absolute;
    top: 5px;
    left: 8px;
    z-index: 1;
  }

  .overlay-header { padding-left: 30px; }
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
    min-height: 18px;
    background: none;
    color: inherit;
  }

  .overlay-button {
    opacity: 0.6;

    &:hover { opacity: 1; }
  }

  .overlay-content { padding: 6px 12px 8px; }
}
</style>
