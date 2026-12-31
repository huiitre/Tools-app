<script setup lang="ts">
import { formatNumber } from '@/utils/formatNumber'
import { formatRelativeTime } from '@/utils/formatRelativeTime'
import type { StationOffer } from '../types/powerplay.types'
import StationName from './StationName.vue'

// quantityLabel : ce que compte la quantité, stock ou demande.
defineProps<{ offer: StationOffer; quantityLabel: string }>()
</script>

<template>
  <div class="offer">
    <span class="goods" :title="offer.name">{{ offer.nameFr ?? offer.name }}</span>
    <StationName :station="offer" :system-name="offer.systemName" />
    <span v-if="offer.distanceLs !== null">{{ formatNumber(Math.round(offer.distanceLs)) }} ls</span>
    <span>{{ formatNumber(offer.price) }} cr</span>
    <span>{{ quantityLabel }} {{ formatNumber(offer.quantity) }}</span>
    <span v-if="offer.largePads === 0">sans grande plateforme</span>
    <span class="age" :title="new Date(offer.observedAt).toLocaleString('fr-FR')">{{ formatRelativeTime(offer.observedAt) }}</span>
  </div>
</template>

<style lang="scss" scoped>
.offer {
  display: flex;
  flex-wrap: wrap;
  gap: 0.1rem 0.9rem;
  color: var(--pico-muted-color);
  font-size: 0.78rem;
  line-height: 1.5;
  font-variant-numeric: tabular-nums;
}

.goods { color: var(--pico-color); }
.age { margin-left: auto; }
</style>
