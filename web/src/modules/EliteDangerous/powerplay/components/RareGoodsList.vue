<script setup lang="ts">
import { copyText } from '@/modules/EliteDangerous/itinerary/utils/itineraryClipboard'
import type { GalaxyPosition } from '@/modules/EliteDangerous/search/types/search.types'
import type { StationOffer } from '../types/powerplay.types'
import StationOfferLine from './StationOfferLine.vue'

// Où acheter des marchandises rares, au dernier stock relevé.
const props = defineProps<{ title: string; offers: StationOffer[]; from: GalaxyPosition }>()

const distance = (offer: StationOffer) => Math.hypot(offer.x - props.from.x, offer.y - props.from.y, offer.z - props.from.z)
  .toLocaleString('fr-FR', { maximumFractionDigits: 1 })
</script>

<template>
  <details open>
    <summary>{{ title }}</summary>
    <p v-if="offers.length === 0" class="muted">Aucune en stock dans les relevés.</p>
    <ul>
      <li v-for="offer in offers" :key="`${offer.marketId}-${offer.symbol}`" class="seller">
        <div class="head">
          <span class="name">{{ offer.systemName }}</span>
          <button type="button" class="icon-button" title="Copier le nom du système" @click="copyText(offer.systemName)">
            <i class="mdi mdi-content-copy" aria-hidden="true" />
          </button>
          <span class="distance">{{ distance(offer) }} al</span>
        </div>
        <StationOfferLine :offer="offer" quantity-label="stock" />
      </li>
    </ul>
  </details>
</template>

<style lang="scss" scoped>
@use '../../engineering/components/engineering.scss';

details { margin: 0; }
summary { margin: 0; font-size: 0.85rem; }
ul { max-height: 20rem; margin: 0.5rem 0 0; padding: 0; overflow-y: auto; }
.muted { margin: 0.5rem 0 0; color: var(--pico-muted-color); font-size: 0.78rem; }

.seller {
  margin: 0;
  padding: 0.45rem 0;
  font-size: 0.82rem;
  list-style: none;
  border-top: 1px solid var(--pico-muted-border-color);
}

.head { display: flex; align-items: center; gap: 0.5rem; }
.name { font-weight: 600; }
.distance { margin-left: auto; font-variant-numeric: tabular-nums; }
</style>
