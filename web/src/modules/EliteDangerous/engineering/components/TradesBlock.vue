<script setup lang="ts">
import { computed } from 'vue'
import { copyText } from '@/modules/EliteDangerous/itinerary/utils/itineraryClipboard'
import { useMaterialTradersStore } from '../store/materialTraders.store'
import type { ShoppingList, TradeSide } from '../types/engineering.types'
import { TRADER_FAMILIES } from '../utils/engineeringLabels'

// Échanges conseillés par type de courtier, dans l'ordre de son interface : reçu, puis donné.
const props = defineProps<{ list: ShoppingList }>()

const store = useMaterialTradersStore()

const families = computed(() => TRADER_FAMILIES
  .map(entry => ({
    ...entry,
    trades: props.list.trades.filter(trade => trade.family === entry.family),
    missing: props.list.materials.some(material => material.family === entry.family && material.missing > 0),
    trader: store.traders.find(trader => trader.family === entry.family),
    uncovered: props.list.materials
      .filter(material => material.family === entry.family)
      .reduce((sum, material) => sum + material.uncovered, 0),
  }))
  .filter(entry => entry.missing))

const sideName = (side: TradeSide) => side.nameFr ?? side.name
</script>

<template>
  <section v-if="families.length > 0" class="card">
    <h4><i class="mdi mdi-swap-horizontal" aria-hidden="true" />Échanges chez les courtiers</h4>
    <div class="families">
      <div v-for="family in families" :key="family.family">
        <h5>
          {{ family.label }} ·
          <span v-if="family.uncovered === 0" class="ready">tout est couvert</span>
          <template v-else>il manquera encore <span class="lacking">{{ family.uncovered }}</span></template>
        </h5>
        <p v-if="family.trader && family.trades.length > 0" class="trader">
          <i class="mdi mdi-map-marker-outline" aria-hidden="true" />
          {{ family.trader.station }} ·
          <button type="button" class="system" title="Copier le nom du système" @click="copyText(family.trader.system)">{{ family.trader.system }}<i class="mdi mdi-content-copy" aria-hidden="true" /></button>
          · {{ Math.round(family.trader.distance) }} al
          <small>({{ Math.round(family.trader.distanceToArrival) }} ls de l'étoile)</small>
        </p>
        <ul>
          <li v-for="trade in family.trades" :key="`${trade.give.symbol}-${trade.receive.symbol}`" class="trade">
            <span class="side" :title="trade.receive.name">
              <b class="ready">{{ trade.receive.count }}</b>
              <span class="grade" :class="`g${trade.receive.grade}`">G{{ trade.receive.grade }}</span>
              <span class="name">{{ sideName(trade.receive) }}</span>
            </span>
            <i class="mdi mdi-arrow-left" aria-label="contre" />
            <span class="side" :title="trade.give.name">
              <b>{{ trade.give.count }}</b>
              <span class="grade" :class="`g${trade.give.grade}`">G{{ trade.give.grade }}</span>
              <span class="name">{{ sideName(trade.give) }}</span>
            </span>
          </li>
        </ul>
      </div>
    </div>
  </section>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

.families {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(23rem, 1fr));
  align-items: start;
  gap: 0.75rem 2rem;

  @media (max-width: 600px) { grid-template-columns: minmax(0, 1fr); }
}

h5 { margin-bottom: 0.2rem; }
ul { margin: 0; padding: 0; }

.trader { margin: 0 0 0.2rem; font-size: 0.82rem; }
.trader small { color: var(--pico-muted-color); }

.system {
  width: auto;
  margin: 0;
  padding: 0;
  color: inherit;
  font-size: inherit;
  line-height: inherit;
  background: none;
  border: none;
  box-shadow: none;

  .mdi { margin-left: 0.25rem; color: var(--pico-muted-color); }
  &:hover { color: var(--pico-primary); }
}

li {
  margin: 0;
  padding: 0.3rem 0;
  font-size: 0.82rem;
  list-style: none;
  border-bottom: 1px solid var(--pico-muted-border-color);

  &:last-child { border-bottom: none; }
}

.trade {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto minmax(0, 1fr);
  align-items: baseline;
  gap: 0 0.5rem;

  > .mdi { color: var(--pico-muted-color); }
}

.side {
  display: grid;
  grid-template-columns: 1.6rem 1.4rem minmax(0, 1fr);
  align-items: baseline;
  gap: 0.35rem;

  b { font-weight: 600; text-align: right; font-variant-numeric: tabular-nums; }
}

.name { overflow: hidden; line-height: 1.5; text-overflow: ellipsis; white-space: nowrap; }
</style>
