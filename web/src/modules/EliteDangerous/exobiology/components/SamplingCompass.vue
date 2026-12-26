<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import type { SamplingSeries, SurfacePosition } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'
import { awaitsAnalysis, isMeasurable, nearestDistanceM, nearestTurn, sampleMarks } from '../utils/sampling'
import { formatCredits } from '@/modules/EliteDangerous/shared/utils/formatCredits'

// Boussole du prélèvement en cours : le commandant au centre, devant lui en haut, ses prélèvements et leur
// distance de colonie autour ; après le 3e, seulement l'attente de l'analyse. Partagée par la page et l'overlay (props seules).
const props = defineProps<{
  series: SamplingSeries
  position: SurfacePosition | null
}>()

// Rayon du cadran dans le repère SVG (-100 à 100).
const DIAL = 88
// Les positions du jeu arrivent toutes les 1 à 3 s : les points glissent de l'une à l'autre.
const GLIDE = 'transform 1s linear'

const awaiting = computed(() => awaitsAnalysis(props.series))
const measurable = computed(() => isMeasurable(props.series, props.position))
const marks = computed(() => measurable.value && props.position ? sampleMarks(props.series, props.position) : [])
const nearest = computed(() => nearestDistanceM(marks.value))
const range = computed(() => props.series.colonyRangeM)
const farEnough = computed(() => nearest.value !== null && range.value !== null && nearest.value >= range.value)

// Échelle : tous les points et leur cercle tiennent dans le cadran, au moins 1,5 fois la distance de colonie.
const scale = computed(() => {
  const r = range.value ?? 100
  const widest = Math.max(r * 1.5, ...marks.value.map(mark => mark.distanceM + r))
  return DIAL / widest
})

const dots = computed(() => marks.value.map(mark => ({
  x: mark.x * scale.value,
  // SVG : y vers le bas.
  y: -mark.y * scale.value,
  inside: range.value !== null && mark.distanceM < range.value,
})))

// Le nord tourne autour du centre, à l'opposé du cap, par le plus court chemin.
const northAngle = ref(-(props.position?.heading ?? 0))
watch(() => props.position?.heading, heading => {
  if (heading !== undefined) northAngle.value = nearestTurn(northAngle.value, -heading)
})

const status = computed(() => {
  if (awaiting.value) return { text: 'Analyse en cours', tone: 'warn' }
  if (!props.position || (props.series.bodyName !== null && props.series.bodyName !== props.position.bodyName)) return { text: 'Hors de la planète', tone: 'muted' }
  if (!measurable.value) return { text: 'Premier prélèvement non localisé', tone: 'muted' }
  if (farEnough.value) return { text: 'Assez loin', tone: 'ok' }
  if (nearest.value !== null && range.value !== null) return { text: `encore ${Math.max(1, Math.ceil(range.value - nearest.value))} m`, tone: 'warn' }
  return { text: '', tone: 'muted' }
})
</script>

<template>
  <div class="sampling-compass">
    <svg v-if="!awaiting" class="dial" viewBox="-100 -100 200 200" role="img" :aria-label="`Boussole de prélèvement : ${status.text}`">
      <circle class="ring" r="88" />
      <circle class="ring inner" r="44" />
      <g v-for="(dot, index) in dots" :key="index" :style="{ transform: `translate(${dot.x}px, ${dot.y}px)`, transition: GLIDE }">
        <circle class="colony" :class="{ inside: dot.inside }" :r="(range ?? 0) * scale" />
        <circle class="point" :class="{ inside: dot.inside }" r="4" />
      </g>
      <g :style="{ transform: `rotate(${northAngle}deg)`, transition: GLIDE }">
        <!-- Contre-rotation : le N reste droit pendant qu'il fait le tour. -->
        <g :style="{ transform: `translate(0px, -${DIAL}px) rotate(${-northAngle}deg)`, transition: GLIDE }">
          <circle class="north-bg" r="9" />
          <text class="north" text-anchor="middle" dominant-baseline="central">N</text>
        </g>
      </g>
      <path class="me" d="M 0 -9 L 7 7 L 0 3 L -7 7 Z" />
    </svg>

    <div class="info">
      <div class="species">
        <i class="mdi mdi-leaf" aria-hidden="true" />
        <strong>{{ series.species }}</strong>
        <span v-if="series.value" class="value">{{ formatCredits(series.value) }}</span>
      </div>
      <div class="stage" :title="`${series.stage} prélèvement(s) sur 3`">
        <span v-for="step in 3" :key="step" class="step" :class="{ done: step <= series.stage }" />
        <span class="caption">{{ series.stage }}/3</span>
      </div>
      <strong class="status" :class="status.tone">
        {{ status.text }}<i v-if="status.tone === 'ok'" class="mdi mdi-check-circle" aria-hidden="true" />
      </strong>
      <span v-if="!awaiting" class="caption">
        <template v-if="nearest !== null">Plus proche : {{ Math.round(nearest) }} m · </template>
        <template v-if="range !== null">colonie {{ range }} m</template>
      </span>
    </div>
  </div>
</template>

<style lang="scss" scoped>
.sampling-compass {
  display: flex;
  align-items: center;
  gap: 0.9rem;
}

.dial {
  flex: none;
  width: 9rem;
  height: 9rem;
}

.ring {
  fill: rgba(255, 255, 255, 0.03);
  stroke: rgba(255, 255, 255, 0.25);
  stroke-width: 1;

  &.inner { fill: none; stroke-dasharray: 3 4; }
}

.colony {
  transition: r 1s linear;
  fill: rgba(62, 207, 142, 0.12);
  stroke: #3ecf8e;
  stroke-width: 1.2;

  &.inside { fill: rgba(229, 72, 77, 0.16); stroke: #e5484d; }
}

.point {
  fill: #3ecf8e;

  &.inside { fill: #e5484d; }
}

.north-bg { fill: rgba(0, 0, 0, 0.6); }

.north {
  fill: #f5c542;
  font-size: 11px;
  font-weight: 700;
}

.me { fill: #fff; }

.info {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  min-width: 0;
}

.species {
  display: flex;
  align-items: baseline;
  gap: 0.4rem;
  white-space: nowrap;

  .mdi { color: #3ecf8e; }
  strong { overflow: hidden; text-overflow: ellipsis; }
}

.value {
  color: #f5c542;
  font-weight: 700;
}

.stage {
  display: flex;
  align-items: center;
  gap: 0.3rem;
}

.step {
  width: 0.6rem;
  height: 0.6rem;
  border: 1px solid #3ecf8e;
  border-radius: 50%;

  &.done { background: #3ecf8e; }
}

.status {
  font-size: 1.25em;

  &.ok { color: #3ecf8e; }
  &.warn { color: #f5c542; }
  &.muted { color: var(--pico-muted-color, #999); font-size: 1em; font-weight: 500; }

  .mdi { margin-left: 0.3rem; }
}

.caption {
  color: var(--pico-muted-color, #999);
  font-size: 0.8em;
}
</style>
