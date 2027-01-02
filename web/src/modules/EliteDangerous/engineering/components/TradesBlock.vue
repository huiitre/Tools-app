<script setup lang="ts">
import { computed } from 'vue'
import { displayName } from '@/modules/EliteDangerous/shared/utils/displayName'
import { useMaterialTradersStore } from '../store/materialTraders.store'
import type { ShoppingList } from '../types/engineering.types'
import { traderFamilies } from '../utils/traderFamilies'
import { tradeLines } from '../utils/traderLines'
import CopySystemButton from './CopySystemButton.vue'

// Échanges conseillés par type de courtier, dans l'ordre de son interface : reçu, puis donné.
const props = defineProps<{ list: ShoppingList }>()

const store = useMaterialTradersStore()

// La famille qui a le plus d'échanges en premier : les autres s'empilent dans la colonne d'à côté.
const families = computed(() => traderFamilies(props.list, store.traders)
  .filter(entry => entry.missing > 0)
  .sort((a, b) => b.trades.length - a.trades.length))
</script>

<template>
  <section v-if="families.length > 0" class="card">
    <h4><i class="mdi mdi-swap-horizontal" aria-hidden="true" />Échanges chez les courtiers</h4>
    <div class="families">
      <div v-for="family in families" :key="family.family" class="family">
        <h5>
          {{ family.label }} ·
          <span v-if="family.uncovered === 0" class="ready">tout est couvert</span>
          <template v-else>il manquera encore <span class="lacking">{{ family.uncovered }}</span></template>
        </h5>
        <p v-if="family.trader && family.trades.length > 0" class="trader">
          <i class="mdi mdi-map-marker-outline" aria-hidden="true" />
          {{ family.trader.station }} ·
          <CopySystemButton :system="family.trader.system" :label="family.trader.system" />
          <button type="button" class="next" title="Courtier suivant" aria-label="Courtier suivant" @click="store.showNext(family.family)">
            <i class="mdi mdi-skip-next" aria-hidden="true" />
          </button>
          · {{ Math.round(family.trader.distance) }} al
          <small>({{ Math.round(family.trader.distanceToArrival) }} ls de l'étoile)</small>
        </p>
        <ul>
          <li v-for="trade in family.trades" :key="`${trade.give.symbol}-${trade.receive.symbol}`" class="trade">
            <span class="side" :title="trade.receive.name">
              <b class="ready">{{ trade.receive.count }}</b>
              <span class="grade" :class="`g${trade.receive.grade}`">G{{ trade.receive.grade }}</span>
              <span class="name">{{ displayName(trade.receive) }}<small>{{ tradeLines(trade).receive }}</small></span>
            </span>
            <i class="mdi mdi-arrow-left" aria-label="contre" />
            <span class="side" :title="trade.give.name">
              <b>{{ trade.give.count }}</b>
              <span class="grade" :class="`g${trade.give.grade}`">G{{ trade.give.grade }}</span>
              <span class="name">{{ displayName(trade.give) }}<small>{{ tradeLines(trade).give }}</small></span>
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
  columns: 2 23rem;
  column-gap: 2rem;
}

.family { break-inside: avoid; }
.family + .family { margin-top: 0.75rem; }

h5 { margin-bottom: 0.2rem; }
ul { margin: 0; padding: 0; }

.trader { margin: 0 0 0.2rem; font-size: 0.82rem; }
.trader small { color: var(--pico-muted-color); }

.next {
  width: auto;
  margin: 0;
  padding: 0 0.25rem;
  color: var(--pico-muted-color);
  font-size: 1rem;
  line-height: 1;
  vertical-align: middle;
  background: none;
  border: none;
  box-shadow: none;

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
.name small { display: block; color: var(--pico-muted-color); font-size: 0.72rem; line-height: 1.3; white-space: normal; }
</style>
