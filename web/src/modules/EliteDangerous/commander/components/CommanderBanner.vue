<script setup lang="ts">
import { computed } from 'vue'
import type { CommanderRank, CommanderState, GameMode } from '@/modules/EliteDangerous/commander/types/commander.types'
import type { ShipInfo } from '@/modules/EliteDangerous/ship/types/ship.types'
import { isTopRank, MAIN_RANK_KINDS, RANK_KIND_LABELS, rankName } from '@/modules/EliteDangerous/commander/utils/ranks'
import { formatCredits } from '@/modules/EliteDangerous/exobiology/utils/formatCredits'
import { formatNumber } from '@/utils/formatNumber'

// Commandant en jeu : solde, vaisseau, mode de jeu et rangs. Props seules.
const props = defineProps<{
  commander: CommanderState
  ship: ShipInfo | null
}>()

const GAME_MODES: Record<GameMode, string> = { Open: 'Open', Solo: 'Solo', Group: 'Groupe privé' }

const gameMode = computed(() => {
  const mode = props.commander.gameMode
  if (!mode) return null
  return mode === 'Group' && props.commander.group ? `${GAME_MODES[mode]} · ${props.commander.group}` : GAME_MODES[mode]
})
const mainRanks = computed(() => props.commander.ranks.filter(item => MAIN_RANK_KINDS.includes(item.kind)))
const otherRanks = computed(() => props.commander.ranks.filter(item => !MAIN_RANK_KINDS.includes(item.kind)))

function progressLabel(item: CommanderRank): string {
  if (isTopRank(item.kind, item.rank)) return 'max'
  return item.progress === null ? '' : `${item.progress} %`
}

function rankTitle(item: CommanderRank): string {
  const progress = progressLabel(item)
  return `${RANK_KIND_LABELS[item.kind]} : ${rankName(item.kind, item.rank)}${progress ? ` (${progress})` : ''}`
}
</script>

<template>
  <div class="commander">
    <div class="identity">
      <i class="mdi mdi-account-circle avatar" aria-hidden="true" />
      <div>
        <strong class="name">CMDR {{ commander.name }}</strong>
        <small v-if="gameMode" class="mode">{{ gameMode }}</small>
      </div>
    </div>

    <ul class="facts">
      <li>
        <span class="label">Crédits</span>
        <strong class="credits">{{ commander.credits === null ? '—' : `${formatNumber(commander.credits)} cr` }}</strong>
      </li>
      <li v-if="ship">
        <span class="label">Vaisseau</span>
        <strong>{{ ship.type }}<small v-if="ship.name || ship.ident" class="ship-id">{{ [ship.name, ship.ident].filter(Boolean).join(' · ') }}</small></strong>
      </li>
      <li v-if="ship">
        <span class="label">Portée de saut</span>
        <strong>{{ ship.maxJumpRangeLy.toLocaleString('fr-FR', { maximumFractionDigits: 1 }) }} al</strong>
      </li>
      <li v-if="ship">
        <span class="label">Rachat</span>
        <strong>{{ formatCredits(ship.rebuy) }}</strong>
      </li>
    </ul>

    <div v-if="commander.ranks.length" class="ranks">
      <div v-for="item in mainRanks" :key="item.kind" class="main-rank" :title="rankTitle(item)">
        <span class="label">{{ RANK_KIND_LABELS[item.kind] }}</span>
        <span class="rank-line">
          <strong>{{ rankName(item.kind, item.rank) }}</strong>
          <small>{{ progressLabel(item) }}</small>
        </span>
        <progress :value="isTopRank(item.kind, item.rank) ? 100 : item.progress ?? 0" max="100" />
      </div>
      <ul class="other-ranks">
        <li v-for="item in otherRanks" :key="item.kind" :title="rankTitle(item)">
          <span class="label">{{ RANK_KIND_LABELS[item.kind] }}</span>
          {{ rankName(item.kind, item.rank) }}
          <small v-if="progressLabel(item)">{{ progressLabel(item) }}</small>
        </li>
      </ul>
    </div>
  </div>
</template>

<style lang="scss" scoped>
.commander {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-start;
  gap: 0.75rem 1.5rem;
}

.identity {
  display: flex;
  align-items: center;
  gap: 0.6rem;
  min-width: 12rem;

  .avatar { color: var(--pico-muted-color); font-size: 2rem; line-height: 1; }
  .name { display: block; font-size: 1.05rem; }
  .mode { color: var(--pico-muted-color); font-size: 0.78rem; }
}

.facts {
  display: flex;
  flex: 1;
  flex-wrap: wrap;
  gap: 1.5rem;
  margin: 0;
  padding: 0;
  list-style: none;

  li {
    display: flex;
    flex-direction: column;
    margin: 0;
    list-style: none;
  }

  strong { font-variant-numeric: tabular-nums; }
  .credits { color: #f5c542; }
  .ship-id { margin-left: 0.35rem; color: var(--pico-muted-color); font-size: 0.78rem; font-weight: 400; }
}

.label {
  color: var(--pico-muted-color);
  font-size: 0.75rem;
  white-space: nowrap;
}

.ranks {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.75rem 1.5rem;
  width: 100%;
  padding-top: 0.6rem;
  border-top: 1px solid var(--pico-muted-border-color);
}

.main-rank {
  display: flex;
  flex-direction: column;
  min-width: 11rem;

  .rank-line {
    display: flex;
    align-items: baseline;
    justify-content: space-between;
    gap: 0.5rem;

    small { color: var(--pico-muted-color); font-size: 0.75rem; }
  }

  progress { height: 0.3rem; margin: 0.2rem 0 0; }
}

.other-ranks {
  display: flex;
  flex: 1;
  flex-wrap: wrap;
  gap: 0.3rem 1rem;
  margin: 0;
  padding: 0;
  list-style: none;
  font-size: 0.8rem;

  li { margin: 0; list-style: none; white-space: nowrap; }
  .label { margin-right: 0.25rem; }
  small { color: var(--pico-muted-color); font-size: 0.72rem; }
}
</style>
