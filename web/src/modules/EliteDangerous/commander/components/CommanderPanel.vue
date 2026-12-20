<script setup lang="ts">
import { computed } from 'vue'
import type { CommanderRank, CommanderState, GameMode } from '@/modules/EliteDangerous/commander/types/commander.types'
import type { ShipInfo } from '@/modules/EliteDangerous/ship/types/ship.types'
import { isTopRank, MAIN_RANK_KINDS, RANK_KIND_LABELS, rankName } from '@/modules/EliteDangerous/commander/utils/ranks'
import { formatCredits } from '@/modules/EliteDangerous/exobiology/utils/formatCredits'
import { formatNumber } from '@/utils/formatNumber'

// Colonne du commandant en jeu : solde, vaisseau, mode de jeu et rangs. Props seules.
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

function progressValue(item: CommanderRank): number {
  return isTopRank(item.kind, item.rank) ? 100 : item.progress ?? 0
}
</script>

<template>
  <div class="commander">
    <header class="identity">
      <i class="mdi mdi-account-circle avatar" aria-hidden="true" />
      <div class="who">
        <strong class="name">CMDR {{ commander.name }}</strong>
        <small v-if="gameMode" class="mode">{{ gameMode }}</small>
      </div>
    </header>

    <div class="credits">
      <span class="label">Crédits</span>
      <strong>{{ commander.credits === null ? '—' : `${formatNumber(commander.credits)} cr` }}</strong>
    </div>

    <section v-if="ship" class="block">
      <h5><i class="mdi mdi-rocket-launch-outline" aria-hidden="true" /> Vaisseau</h5>
      <strong class="ship-type">{{ ship.type }}</strong>
      <small v-if="ship.name || ship.ident" class="ship-id">{{ [ship.name, ship.ident].filter(Boolean).join(' · ') }}</small>
      <dl>
        <dt>Portée de saut</dt>
        <dd>{{ ship.maxJumpRangeLy.toLocaleString('fr-FR', { maximumFractionDigits: 1 }) }} al</dd>
        <dt>Rachat</dt>
        <dd>{{ formatCredits(ship.rebuy) }}</dd>
      </dl>
    </section>

    <section v-if="commander.ranks.length" class="block">
      <h5><i class="mdi mdi-medal-outline" aria-hidden="true" /> Rangs</h5>
      <ul class="ranks">
        <li v-for="item in mainRanks" :key="item.kind" class="rank main">
          <span class="rank-head">
            <span class="label">{{ RANK_KIND_LABELS[item.kind] }}</span>
            <small>{{ progressLabel(item) }}</small>
          </span>
          <strong>{{ rankName(item.kind, item.rank) }}</strong>
          <progress :value="progressValue(item)" max="100" />
        </li>
        <li v-for="item in otherRanks" :key="item.kind" class="rank">
          <span class="rank-head">
            <span class="label">{{ RANK_KIND_LABELS[item.kind] }}</span>
            <small>{{ progressLabel(item) }}</small>
          </span>
          <span class="rank-name">{{ rankName(item.kind, item.rank) }}</span>
          <progress :value="progressValue(item)" max="100" />
        </li>
      </ul>
    </section>
  </div>
</template>

<style lang="scss" scoped>
.commander {
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

.identity {
  display: flex;
  align-items: center;
  gap: 0.6rem;
  min-width: 0;

  .avatar { color: var(--pico-muted-color); font-size: 2.2rem; line-height: 1; }
  .who { display: flex; flex-direction: column; min-width: 0; }
  .name { overflow: hidden; font-size: 1.05rem; text-overflow: ellipsis; white-space: nowrap; }
  .mode { color: var(--pico-muted-color); font-size: 0.78rem; }
}

.credits {
  display: flex;
  flex-direction: column;

  strong { color: #f5c542; font-size: 1.15rem; font-variant-numeric: tabular-nums; }
}

.block {
  display: flex;
  flex-direction: column;
  margin: 0;
  padding-top: 0.75rem;
  border-top: 1px solid var(--pico-muted-border-color);

  h5 {
    margin: 0 0 0.5rem;
    color: var(--pico-muted-color);
    font-size: 0.75rem;
    font-weight: 600;
    letter-spacing: 0.04em;
    text-transform: uppercase;
  }
}

.ship-id { color: var(--pico-muted-color); font-size: 0.78rem; }

dl {
  display: grid;
  grid-template-columns: 1fr auto;
  gap: 0.2rem 0.75rem;
  margin: 0.5rem 0 0;
  font-size: 0.85rem;

  dt { margin: 0; color: var(--pico-muted-color); font-weight: 400; }
  dd { margin: 0; font-variant-numeric: tabular-nums; font-weight: 600; text-align: right; }
}

.label {
  color: var(--pico-muted-color);
  font-size: 0.75rem;
  white-space: nowrap;
}

.ranks {
  display: flex;
  flex-direction: column;
  gap: 0.55rem;
  margin: 0;
  padding: 0;
  list-style: none;
}

.rank {
  display: flex;
  flex-direction: column;
  margin: 0;
  list-style: none;

  .rank-head {
    display: flex;
    align-items: baseline;
    justify-content: space-between;
    gap: 0.5rem;

    small { color: var(--pico-muted-color); font-size: 0.72rem; font-variant-numeric: tabular-nums; }
  }

  .rank-name { font-size: 0.85rem; }

  progress { height: 0.2rem; margin: 0.2rem 0 0; }

  &.main strong { font-size: 0.95rem; }
  &.main progress { height: 0.3rem; }
}

// Écran étroit : la colonne passe au-dessus de la page, les rangs se rangent sur deux colonnes.
@media (max-width: 900px) {
  .ranks {
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
    gap: 0.55rem 1.5rem;
  }
}
</style>
