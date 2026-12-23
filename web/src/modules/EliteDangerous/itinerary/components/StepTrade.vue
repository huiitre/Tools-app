<script setup lang="ts">
import { computed } from 'vue'
import type { ItineraryTradeStep } from '../types/itinerary.types'
import { copyText } from '../utils/itineraryClipboard'
import { formatCr, formatLightSeconds, formatPrice } from '../utils/itineraryFormat'

const props = defineProps<{ trade: ItineraryTradeStep }>()

const pricesDate = computed(() => {
  if (!props.trade.prices_updated_at) return null
  return new Date(props.trade.prices_updated_at * 1000).toLocaleString('fr-FR', { dateStyle: 'short', timeStyle: 'short' })
})
</script>

<template>
  <div class="step-trade">
    <div class="station">
      <span class="station-name" title="Copier le nom de la station" @click="copyText(trade.station)">{{ trade.station }}</span>
      <span class="muted">{{ formatLightSeconds(trade.distance_to_arrival) }}</span>
      <span v-if="pricesDate" class="muted">Prix du {{ pricesDate }}</span>
      <span v-if="trade.profit" class="profit">+ {{ formatCr(trade.profit) }}</span>
    </div>

    <div v-for="goods in trade.sell" :key="`sell-${goods.name}`" class="goods">
      <span class="action sell">Vendre</span>
      <span class="goods-name">{{ goods.name }}</span>
      <span v-if="goods.amount" class="muted">{{ goods.amount }} t</span>
      <span class="muted">{{ formatPrice(goods.price) }} / t</span>
    </div>

    <div v-for="goods in trade.buy" :key="`buy-${goods.name}`" class="goods">
      <span class="action buy">Acheter</span>
      <span class="goods-name">{{ goods.name }}</span>
      <span v-if="goods.amount" class="muted">{{ goods.amount }} t</span>
      <span class="muted">{{ formatPrice(goods.price) }} / t</span>
    </div>
  </div>
</template>

<style lang="scss" scoped>
.step-trade {
  display: flex;
  flex-direction: column;
  gap: 0.35rem;
  padding: 0.6rem 0.9rem;
  border-top: 1px solid var(--pico-card-border-color);
  font-size: 0.82rem;
}

.station,
.goods {
  display: flex;
  flex-wrap: wrap;
  align-items: baseline;
  gap: 0.75rem;
}

.station-name {
  font-weight: 600;
  cursor: pointer;
  &:hover { color: var(--pico-primary); }
}

.goods-name { font-weight: 500; }
.muted { color: var(--pico-muted-color); }

.profit {
  margin-left: auto;
  color: #3ecf8e;
  font-weight: 600;
}

.action {
  width: 4rem;
  font-weight: 600;

  &.sell { color: #3ecf8e; }
  &.buy  { color: #3ea6e0; }
}
</style>
