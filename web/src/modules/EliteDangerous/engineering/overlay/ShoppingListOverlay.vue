<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { setGameTexts } from '@/modules/EliteDangerous/gameTexts/gameText'
import { useOverlayContent } from '@/modules/Core/Overlay/composables/useOverlayContent'
import { displayName } from '@/modules/EliteDangerous/shared/utils/displayName'
import type { MaterialTrade } from '../types/engineering.types'
import type { ShoppingOverlayContent } from '../utils/shoppingOverlay'
import { tradeLines } from '../utils/traderLines'

const props = defineProps<{ texts: Record<string, string>; content: ShoppingOverlayContent; tradesShown: boolean; toFindShown: boolean }>()

watch(() => props.texts, setGameTexts, { immediate: true })

const COPIED_FEEDBACK_MS = 1200
// Une longue liste défile au lieu de dépasser de l'écran.
const maxHeight = `${Math.round(window.screen.availHeight * 0.6)}px`

const { emit, copy } = useOverlayContent()
const copiedSystem = ref<string | null>(null)
let copiedTimer: ReturnType<typeof setTimeout> | null = null

function copySystem(system: string) {
  copy(system)
  copiedSystem.value = system
  if (copiedTimer) clearTimeout(copiedTimer)
  copiedTimer = setTimeout(() => { copiedSystem.value = null }, COPIED_FEEDBACK_MS)
}

const hasTrades = computed(() => props.content.families.some(entry => entry.trades.length > 0))

function sides(trade: MaterialTrade) {
  const lines = tradeLines(trade)
  return [{ ...trade.receive, received: true, line: lines.receive }, { ...trade.give, received: false, line: lines.give }]
}
</script>

<template>
  <div class="shopping-overlay" :style="{ maxHeight }">
    <p v-if="content.message" class="message">{{ content.message }}</p>

    <div v-if="hasTrades || content.toFind.length > 0" class="toggles">
      <button v-if="hasTrades" type="button" class="toggle" @click="emit('toggle-trades')">
        <i class="mdi" :class="tradesShown ? 'mdi-eye-off-outline' : 'mdi-eye-outline'" aria-hidden="true" />
        {{ tradesShown ? 'Masquer les échanges' : 'Afficher les échanges' }}
      </button>
      <button v-if="content.toFind.length > 0" type="button" class="toggle" @click="emit('toggle-to-find')">
        <i class="mdi" :class="toFindShown ? 'mdi-eye-off-outline' : 'mdi-eye-outline'" aria-hidden="true" />
        {{ toFindShown ? 'Masquer le reste à trouver' : 'Afficher le reste à trouver' }}
      </button>
    </div>

    <section v-for="entry in content.families" :key="entry.family">
      <h6>{{ entry.label }}<template v-if="entry.uncovered > 0"> - il manque encore <span class="lacking">{{ entry.uncovered }}</span></template></h6>
      <div v-if="entry.trader && entry.trades.length > 0" class="trader">
        <button type="button" class="system" title="Copier le nom du système" @click="copySystem(entry.trader.system)">{{ entry.trader.system }}</button>
        <span class="station">{{ entry.trader.station }}</span>
        <button type="button" class="next" title="Courtier suivant" aria-label="Courtier suivant" @click="emit('next-trader', entry.family)">
          <i class="mdi mdi-skip-next" aria-hidden="true" />
        </button>
        <span class="distance">{{ copiedSystem === entry.trader.system ? 'Copié' : `${Math.round(entry.trader.distance)} al · ${Math.round(entry.trader.distanceToArrival)} ls` }}</span>
      </div>
      <div v-if="tradesShown && entry.trades.length > 0" class="trades">
        <div v-for="trade in entry.trades" :key="`${trade.give.symbol}-${trade.receive.symbol}`" class="row">
          <template v-for="side in sides(trade)" :key="side.symbol">
            <span v-if="!side.received" class="arrow" aria-label="contre">←</span>
            <span class="count" :class="{ ready: side.received }">{{ side.count }}</span>
            <span class="grade" :class="`g${side.grade}`">G{{ side.grade }}</span>
            <span class="name">{{ displayName(side) }}<small>{{ side.line }}</small></span>
          </template>
        </div>
      </div>
    </section>

    <section v-if="toFindShown && content.toFind.length > 0">
      <h6>Reste à trouver</h6>
      <div class="to-find">
        <div v-for="material in content.toFind" :key="material.symbol" class="row">
          <span class="count lacking">{{ material.uncovered }}</span>
          <span class="grade" :class="`g${material.grade}`"><template v-if="material.grade">G{{ material.grade }}</template></span>
          <span class="name">{{ displayName(material) }}</span>
        </div>
      </div>
    </section>
  </div>
</template>

<style lang="scss" scoped>
@use '../components/engineering.scss';

.shopping-overlay {
  // Fond toujours sombre : les couleurs de la page se mélangent à du clair, quel que soit le thème.
  --pico-color: #eee;
  --pico-muted-color: #999;
  display: flex;
  flex-direction: column;
  gap: 8px;
  min-height: 0;
  overflow: hidden auto;
  // Place de la barre de défilement comptée dans la largeur, prise sur la marge du cadre.
  margin-right: -8px;
  scrollbar-gutter: stable;
  scrollbar-width: thin;
  scrollbar-color: #555 transparent;

  > * { flex-shrink: 0; }

  // Largeur voulue quand l'overlay est libre ; collé à un plus étroit, il se resserre.
  &::before {
    content: '';
    flex-shrink: 0;
    width: 460px;
    max-width: 100%;
    margin-bottom: -8px;
  }
}

h6 { margin: 0 0 2px; color: #999; font-size: 11px; font-weight: 400; }
.message { margin: 0; color: #999; font-size: 12px; }

.toggles { display: flex; flex-wrap: wrap; gap: 2px 16px; }

.toggle {
  width: auto;
  margin: 0;
  padding: 0;
  color: #bbb;
  font: inherit;
  font-size: 12px;
  background: none;
  border: none;
  box-shadow: none;

  &:hover { color: #eee; }
}

.trader {
  display: flex;
  align-items: baseline;
  gap: 0.5rem;
  margin-bottom: 2px;
}

.system {
  width: auto;
  margin: 0;
  padding: 0;
  color: inherit;
  font: inherit;
  font-weight: 600;
  background: none;
  border: none;
  box-shadow: none;
  cursor: copy;

  &:hover { text-decoration: underline; }
}

.next {
  width: auto;
  margin: 0;
  padding: 0 4px;
  color: #bbb;
  font-size: 16px;
  line-height: 1;
  background: none;
  border: none;
  box-shadow: none;

  &:hover { color: #eee; }
}

.station { min-width: 0; color: #bbb; font-size: 12px; white-space: normal; }
.name { min-width: 0; white-space: normal; overflow-wrap: anywhere; }
.name small { display: block; color: #999; font-size: 10px; line-height: 1.2; }
.distance { margin-left: auto; color: #999; font-size: 12px; }

// Un nom trop long passe à la ligne : jamais de défilement horizontal.
.trades, .to-find { display: grid; align-items: baseline; gap: 0 5px; font-size: 12px; }
.trades { grid-template-columns: 18px 18px minmax(0, 1fr) auto 18px 18px minmax(0, 1fr); }
.to-find { grid-template-columns: 18px 18px minmax(0, 1fr); }
.row { display: contents; }

.count { font-weight: 600; text-align: right; font-variant-numeric: tabular-nums; }
.arrow { margin: 0 4px; color: #777; }
.grade { font-size: 11px; }
</style>
