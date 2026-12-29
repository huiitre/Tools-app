<script setup lang="ts">
import { useOverlayContent } from '@/modules/Core/Overlay/composables/useOverlayContent'
import MissionIcon from '../components/MissionIcon.vue'
import MissionLines from '../components/MissionLines.vue'
import type { MissionProgress } from '../objectives/missionObjective.types'
import type { Mission } from '../types/missions.types'

// Missions cochées sur le tableau de bord.
defineProps<{ missions: Mission[]; progress: Record<number, MissionProgress> }>()

const { copy } = useOverlayContent()
// Une longue liste défile au lieu de dépasser de l'écran.
const maxHeight = `${Math.round(window.screen.availHeight * 0.6)}px`
</script>

<template>
  <div class="missions-overlay" :style="{ maxHeight }">
    <span class="heading"><MissionIcon /> Missions</span>
    <MissionLines class="lines" :missions="missions" :progress="progress" @copy="copy" />
  </div>
</template>

<style lang="scss" scoped>
.missions-overlay {
  // Fond toujours sombre, quel que soit le thème.
  --pico-color: #eee;
  --pico-muted-color: #999;
  display: flex;
  flex-direction: column;
  // Largeur voulue quand l'overlay est libre ; collé à un plus étroit, il se resserre.
  width: 460px;
  max-width: 100%;
  min-height: 0;
}

.heading {
  display: flex;
  flex: none;
  align-items: center;
  gap: 0.35rem;
  margin-bottom: 2px;
  color: var(--pico-muted-color);
  font-size: 0.85em;
}

.lines {
  min-height: 0;
  overflow-y: auto;
  scrollbar-width: thin;
  scrollbar-color: #555 transparent;
}
</style>
