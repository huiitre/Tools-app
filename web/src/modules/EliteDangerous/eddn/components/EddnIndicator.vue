<script setup lang="ts">
import { computed, onMounted, onUnmounted } from 'vue'
import { useEddnStore } from '../store/eddn.store'
import type { EddnState } from '../types/eddn.types'

// Débit d'EDDN dans l'en-tête d'Elite. La réception se coupe dans les paramètres du module.
const DESCRIPTIONS: Record<EddnState, string> = {
  off: 'Réception coupée sur ce poste, dans les paramètres.',
  stopped: 'Écoute coupée sur le serveur par un administrateur.',
  silent: 'Plus aucun message pour le moment.',
  live: 'Données partagées en direct par les joueurs.',
}

const eddn = useEddnStore()

const label = computed(() => {
  if (eddn.state === 'off') return 'EDDN coupé'
  if (eddn.state === 'stopped') return 'EDDN arrêté'
  return `EDDN ${(eddn.activity?.messagesPerMinute ?? 0).toLocaleString('fr-FR')}/min`
})

onMounted(eddn.start)
onUnmounted(eddn.stop)
</script>

<template>
  <span v-if="eddn.activity?.available" class="eddn-indicator" :class="eddn.state" :title="DESCRIPTIONS[eddn.state]">
    <span class="dot" aria-hidden="true" />
    {{ label }}
  </span>
</template>

<style lang="scss" scoped>
.eddn-indicator {
  display: flex;
  align-items: center;
  gap: 0.4rem;
  padding: 0.25rem 0.6rem;
  color: var(--pico-muted-color);
  font-size: 0.8rem;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.dot {
  width: 0.5rem;
  height: 0.5rem;
  border-radius: 50%;
  background: var(--pico-muted-color);

  .live & { background: var(--pico-ins-color); }
  .silent & { background: #d97706; }
}
</style>
