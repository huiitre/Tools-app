<script setup lang="ts">
import { computed } from 'vue'
import type { NextJump } from '@/modules/EliteDangerous/navigation/types/plottedRoute.types'
import { isScoopable } from '@/modules/EliteDangerous/navigation/utils/nextJump'
import type { FuelLevel } from '@/modules/EliteDangerous/ship/types/ship.types'
import { starLabel } from '../bodyLabels'
import { starWord } from '../utils/starLook'
import StarGlyph from './StarGlyph.vue'
import FuelGauge from './FuelGauge.vue'
import RouteScoopStrip from './RouteScoopStrip.vue'

// Prochain saut, comme l'overlay d'Elite Nexus : étoile, écopable, carburant, étapes suivantes, destination.
const props = defineProps<{
  nextJump: NextJump
  fuel: FuelLevel | null
  // FSD en charge ou en hyperespace.
  jumping?: boolean
}>()

const word = computed(() => starWord(props.nextJump.starClass, props.nextJump.scoopable))
const destinationWord = computed(() => props.nextJump.destinationStarClass ? starWord(props.nextJump.destinationStarClass, isScoopable(props.nextJump.destinationStarClass)) : null)
const destinationName = computed(() => props.nextJump.isLastJump ? 'Dernier saut de la route' : props.nextJump.destination)

function formatJumpLy(ly: number): string {
  return `${ly.toLocaleString('fr-FR', { maximumFractionDigits: 1 })} al`
}

function formatLy(ly: number): string {
  return `${Math.round(ly).toLocaleString('fr-FR')} al`
}
</script>

<template>
  <div class="next-jump">
    <div class="header">
      <StarGlyph :star-class="nextJump.starClass" :size="44" />
      <div class="title">
        <span class="caption-row">
          <span class="caption">{{ jumping ? 'Saut en cours vers' : 'Prochain saut' }}</span>
          <RouteScoopStrip :steps="nextJump.ahead" />
        </span>
        <strong class="name">{{ nextJump.name }}</strong>
        <span class="caption">
          {{ starLabel(nextJump.starClass) }}<template v-if="nextJump.jumpLy !== null"> · <strong class="jump-ly">{{ formatJumpLy(nextJump.jumpLy) }}</strong></template>
        </span>
      </div>
      <div v-if="nextJump.remainingJumps !== null" class="jumps">
        <strong>{{ nextJump.remainingJumps }}</strong>
        <span class="caption">{{ nextJump.remainingJumps > 1 ? 'sauts' : 'saut' }}</span>
      </div>
    </div>

    <div class="spread">
      <span class="word" :class="word.risk">
        <i class="mdi" :class="word.risk === 'ok' ? 'mdi-check-circle' : 'mdi-alert'" />
        {{ word.label }}
      </span>
    <FuelGauge v-if="fuel" :fuel="fuel" />
    </div>

    <ul v-if="nextJump.upcoming.length" class="upcoming">
      <li v-for="step in nextJump.upcoming" :key="step.id64">
        <StarGlyph :star-class="step.starClass" :size="16" />
        <span class="step-name">{{ step.name }}</span>
        <span class="word small" :class="starWord(step.starClass, isScoopable(step.starClass)).risk">
          {{ starWord(step.starClass, isScoopable(step.starClass)).label }}
        </span>
      </li>
    </ul>

    <div v-if="destinationName" class="destination">
      <i class="mdi mdi-flag-checkered" />
      <span class="step-name">{{ destinationName }}</span>
      <span v-if="destinationWord && !nextJump.isLastJump" class="word small" :class="destinationWord.risk">{{ destinationWord.label }}</span>
      <span v-if="nextJump.remainingLy !== null" class="distance">{{ formatLy(nextJump.remainingLy) }}</span>
    </div>
  </div>
</template>

<style lang="scss" scoped>
.next-jump {
  display: flex;
  flex-direction: column;
  gap: 6px;
}

.header {
  display: flex;
  align-items: center;
  gap: 0.7rem;
}

.title {
  display: flex;
  flex: 1;
  flex-direction: column;
  min-width: 0;
}

.caption-row {
  display: flex;
  align-items: center;
  gap: 0.6rem;
}

.jump-ly { color: #e6e6e6; font-weight: 600; }

.name {
  overflow: hidden;
  font-size: 1.15em;
  font-weight: 700;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.caption {
  font-size: 0.78em;
  opacity: 0.6;
}

.jumps {
  display: flex;
  flex-direction: column;
  align-items: center;
  line-height: 1.1;

  strong { font-size: 1.5em; }
}

.spread {
  display: flex;
  align-items: center;
  gap: 1rem;
}

.word {
  font-weight: 600;

  &.ok { color: #3ecf8e; }
  &.warn { color: #f5c542; }
  &.neutron { color: #5fd4ff; }
  &.small { font-size: 0.8em; }
}


.upcoming {
  display: flex;
  flex-direction: column;
  gap: 3px;
  margin: 0;
  padding: 0;
  list-style: none;

  li {
    display: flex;
    align-items: center;
    gap: 0.5rem;
    margin: 0;
  }
}

.step-name {
  flex: 1;
  overflow: hidden;
  font-size: 0.9em;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.destination {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  padding-top: 4px;
  border-top: 1px solid rgba(255, 255, 255, 0.12);
  font-size: 0.85em;

  .mdi { opacity: 0.6; }
}

.distance { font-weight: 600; }
</style>
