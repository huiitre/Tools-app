<script setup lang="ts">
import { computed } from 'vue'
import type { BodyExobiology, ExobioLine, ExobioState } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'
import { formatCredits } from '../utils/formatCredits'

// Espèces d'un astre, toutes visibles : état, probabilité, valeur. Partagé par la page et l'overlay (props seules).
const props = withDefaults(defineProps<{
  exobiology: BodyExobiology
  // Overlay : une ligne par genre (son espèce la plus rentable), autant que de signaux.
  compact?: boolean
  // Espèces décochées montrées en aperçu, estompées.
  hiddenSpecies?: string[]
}>(), { compact: false, hiddenSpecies: () => [] })

// Sous ce montant, l'espèce ne vaut pas le détour.
const LOW_VALUE = 5_000_000

const STATES: Record<ExobioState, { icon: string; label: string }> = {
  probable: { icon: 'mdi-help-circle-outline', label: 'Probable (avant le scan de surface)' },
  confirmed: { icon: 'mdi-check-circle-outline', label: 'Genre confirmé par le scan de surface' },
  sampled: { icon: 'mdi-flask-outline', label: 'Échantillonnée' },
  analysed: { icon: 'mdi-check-decagram', label: 'Analysée' },
}

const lines = computed(() => props.compact ? compactLines(props.exobiology) : props.exobiology.lines)

function compactLines(exobiology: BodyExobiology): ExobioLine[] {
  const seen: string[] = []
  const kept: ExobioLine[] = []
  for (const line of exobiology.lines) {
    if (seen.includes(line.genus)) continue
    seen.push(line.genus)
    kept.push(line)
  }
  return kept.slice(0, Math.max(exobiology.signals, kept.filter(line => line.samples > 0).length))
}

function percent(line: ExobioLine): string {
  if (line.samples > 0) return line.state === 'analysed' ? 'Analysée' : `${line.samples}/3`
  const value = line.likelihood * 100
  return value < 1 ? '< 1 %' : `${Math.round(value)} %`
}
</script>

<template>
  <div class="exobio" :class="{ compact }">
    <ul>
      <li
        v-for="line in lines"
        :key="line.species"
        :class="[line.state, { low: line.payout < LOW_VALUE && line.samples === 0, masked: hiddenSpecies.includes(line.species) }]"
      >
        <i :class="['mdi', STATES[line.state].icon, 'state']" :title="STATES[line.state].label" />
        <span class="species">
          <span class="name">{{ line.species }}<small v-if="line.colour && !compact"> · {{ line.colour }}</small></span>
          <i v-if="hiddenSpecies.includes(line.species)" class="mdi mdi-eye-off-outline hidden-mark" title="Masquée par le filtre Plantes" />
          <span v-if="line.bonus" class="bonus" title="Premier enregistrement probable : bonus ×5 compris dans la valeur">×5</span>
        </span>
        <span class="likelihood">{{ percent(line) }}</span>
        <span class="value">{{ formatCredits(line.payout) }}</span>
      </li>
    </ul>
  </div>
</template>

<style lang="scss" scoped>
.exobio {
  display: flex;
  flex-direction: column;
  gap: 0.3rem;
}

// Colonnes lues de haut en bas, pour garder l'ordre du tri.
ul {
  column-width: 21rem;
  column-gap: 1.25rem;
  margin: 0;
  padding: 0;
  list-style: none;
}

li {
  display: grid;
  grid-template-columns: 1rem minmax(0, 1fr) 3.6rem 3.8rem;
  align-items: center;
  gap: 0.4rem;
  margin: 0;
  padding: 0.1rem 0;
  list-style: none;
  font-size: 0.8rem;
  break-inside: avoid;

  &.low { opacity: 0.45; }
  &.confirmed .state { color: #6cb6ff; }
  &.sampled .state { color: #f5c542; }
  &.analysed .state { color: #3ecf8e; }
}

.state { color: var(--pico-muted-color); }

.species {
  display: flex;
  align-items: center;
  gap: 0.3rem;
  min-width: 0;
}

// Le nom se tronque, le ×5 reste visible.
.name {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;

  small { color: var(--pico-muted-color); font-size: 0.72rem; }
}

.bonus {
  flex: none;
  padding: 0 0.3em;
  border-radius: 4px;
  background: rgba(245, 197, 66, 0.2);
  color: #f5c542;
  font-size: 0.72rem;
  font-weight: 700;
}

.likelihood,
.value {
  font-variant-numeric: tabular-nums;
  text-align: right;
  white-space: nowrap;
}

.likelihood { color: var(--pico-muted-color); }

li.masked { opacity: 0.4; }

.hidden-mark { flex: none; font-size: 0.8rem; }
.value { font-weight: 600; }

.compact {
  ul { column-width: auto; columns: 1; }
  // Même taille que les lignes d'astres de l'overlay.
  li { font-size: 1em; grid-template-columns: 1em minmax(0, 1fr) 4.5em 4em; padding: 0; }
  .state, .likelihood { color: inherit; opacity: 0.75; }
}
</style>
