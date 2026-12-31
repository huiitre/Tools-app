<script setup lang="ts">
import { computed } from 'vue'
import { copyText } from '@/modules/EliteDangerous/itinerary/utils/itineraryClipboard'
import { formatNumber } from '@/utils/formatNumber'
import { formatRelativeTime } from '@/utils/formatRelativeTime'
import type { PowerplaySystem, StationOffer, StationPlace } from '../types/powerplay.types'
import StationName from './StationName.vue'
import StationOfferLine from './StationOfferLine.vue'
import { progressLabel, stateLabel } from '../utils/powerplayLabels'

const props = defineProps<{ system: PowerplaySystem; distance: number; power: string; offers: StationOffer[]; places: StationPlace[] }>()

// Système inoccupé : la Puissance choisie d'abord, puis ses rivales de la plus avancée à la moins avancée.
const rivals = computed(() => Object.entries(props.system.conflictProgress)
  .sort(([a, progressA], [b, progressB]) => Number(b === props.power) - Number(a === props.power) || progressB - progressA)
  .slice(0, 3)
  .map(([name, progress]) => `${name} ${progressLabel(progress) ?? '?'}`))
const progress = computed(() => progressLabel(props.system.controlProgress))
</script>

<template>
  <li class="system">
    <div class="head">
      <span class="name">{{ system.name }}</span>
      <button type="button" class="icon-button" title="Copier le nom du système" @click="copyText(system.name)">
        <i class="mdi mdi-content-copy" aria-hidden="true" />
      </button>
      <span class="distance">{{ distance.toLocaleString('fr-FR', { maximumFractionDigits: 1 }) }} al</span>
    </div>
    <div class="details">
      <span class="state">{{ stateLabel(system.state) }}<template v-if="progress"> · {{ progress }}</template></span>
      <span v-if="system.controllingPower && system.controllingPower !== power">{{ system.controllingPower }}</span>
      <span v-if="system.anarchy">Anarchie</span>
      <span v-if="rivals.length">{{ rivals.join(' · ') }}</span>
      <template v-if="system.controllingPower">
        <span title="Points de renforcement du cycle en cours"><i class="mdi mdi-shield-outline" aria-hidden="true" /> {{ formatNumber(system.reinforcement ?? 0) }}</span>
        <span title="Points de sape du cycle en cours"><i class="mdi mdi-sword-cross" aria-hidden="true" /> {{ formatNumber(system.undermining ?? 0) }}</span>
      </template>
      <span class="age" :title="new Date(system.observedAt).toLocaleString('fr-FR')">{{ formatRelativeTime(system.observedAt) }}</span>
    </div>
    <div v-for="place in places" :key="place.marketId" class="details">
      <StationName class="state" :station="place" :system-name="system.name" />
      <span v-if="place.distanceLs !== null">{{ formatNumber(Math.round(place.distanceLs)) }} ls</span>
      <span v-if="place.largePads === 0">sans grande plateforme</span>
    </div>
    <StationOfferLine v-for="offer in offers" :key="`${offer.marketId}-${offer.symbol}`" :offer="offer" quantity-label="demande" />
  </li>
</template>

<style lang="scss" scoped>
@use '../../engineering/components/engineering.scss';

.system {
  margin: 0;
  padding: 0.45rem 0;
  font-size: 0.82rem;
  list-style: none;
  border-top: 1px solid var(--pico-muted-border-color);
}

.head { display: flex; align-items: center; gap: 0.5rem; }
.name { font-weight: 600; }
.distance { margin-left: auto; font-variant-numeric: tabular-nums; }

.details {
  display: flex;
  flex-wrap: wrap;
  gap: 0.1rem 0.9rem;
  color: var(--pico-muted-color);
  font-size: 0.78rem;
  line-height: 1.5;
  font-variant-numeric: tabular-nums;
}

.state { color: var(--pico-color); }
.age { margin-left: auto; }
</style>
