<script setup lang="ts">
import { computed } from 'vue'
import type { NextJump } from '@/modules/EliteDangerous/navigation/types/plottedRoute.types'
import { starWord } from '../utils/starLook'
import StarGlyph from './StarGlyph.vue'
import RouteScoopStrip from './RouteScoopStrip.vue'

// Prochain saut sur une ligne, pour la page : étoile, écopable, sauts restants, destination.
const props = defineProps<{
  nextJump: NextJump
  jumping?: boolean
}>()

const word = computed(() => starWord(props.nextJump.starClass, props.nextJump.scoopable))
</script>

<template>
  <div class="next-jump-band">
    <StarGlyph :star-class="nextJump.starClass" :size="28" />
    <span class="caption">{{ jumping ? 'Saut en cours vers' : 'Prochain saut' }}</span>
    <strong class="name">{{ nextJump.name }}</strong>
    <RouteScoopStrip :steps="nextJump.ahead" />
    <span v-if="nextJump.jumpLy !== null" class="muted">{{ nextJump.jumpLy.toLocaleString('fr-FR', { maximumFractionDigits: 1 }) }} al</span>
    <span class="word" :class="word.risk">
      <i class="mdi" :class="word.risk === 'ok' ? 'mdi-check-circle' : 'mdi-alert'" aria-hidden="true" />
      {{ word.label }}
    </span>
    <span class="spacer" />
    <span v-if="nextJump.remainingJumps !== null" class="muted">
      {{ nextJump.remainingJumps }} {{ nextJump.remainingJumps > 1 ? 'sauts' : 'saut' }}
    </span>
    <span v-if="nextJump.destination && !nextJump.isLastJump" class="muted destination">
      <i class="mdi mdi-flag-checkered" aria-hidden="true" /> {{ nextJump.destination }}
      <template v-if="nextJump.remainingLy !== null"> · {{ Math.round(nextJump.remainingLy).toLocaleString('fr-FR') }} al</template>
    </span>
  </div>
</template>

<style lang="scss" scoped>
.next-jump-band {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.6rem;
  font-size: 0.85rem;
}

.caption,
.muted {
  color: var(--pico-muted-color);
  font-size: 0.78rem;
}

.name { font-weight: 600; }
.spacer { flex: 1; }
.destination { white-space: nowrap; }

.word {
  display: inline-flex;
  align-items: center;
  gap: 0.2rem;
  font-size: 0.78rem;
  font-weight: 600;

  &.ok { color: #3ecf8e; }
  &.warn { color: #f5c542; }
  &.neutron { color: #5fd4ff; }
}

</style>
