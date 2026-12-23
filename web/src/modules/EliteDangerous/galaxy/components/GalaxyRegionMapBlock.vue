<script setup lang="ts">
import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import regionMapUrl from '../assets/RegionMap.svg?url'
import { centerOf, centerOn, type MapView, toViewBox, zoomAt } from '../utils/mapView'
import { galaxyToMap, lyToMap } from '../utils/galaxyProjection'
import { BUBBLE_RADIUS_LY, LANDMARKS, type Landmark } from '../utils/landmarks'
import type { MapCarrier } from '../utils/mapCarrier'
import RegionDetailPanel from './RegionDetailPanel.vue'

// Système où est le commandant (coordonnées galactiques), absent sans journal.
const props = defineProps<{
  position: { name: string; x: number; z: number } | null
  carrier: MapCarrier | null
}>()

const ZOOM_STEP = 1.25
// Zoom d'un point d'intérêt choisi dans la liste : la région autour reste visible.
const FOCUS_SCALE = 6
const FLY_MS = 450
// Côté du SVG de klightspeed, en unités SVG.
const MAP_SIZE = 2048
// Le cercle de la bulle n'apparaît qu'à partir de ce rayon à l'écran.
const BUBBLE_MIN_RADIUS_PX = 12
// Au-delà de ce déplacement, un appui sur la carte est un glisser et pas un clic sur une région.
const CLICK_TOLERANCE_PX = 5

const frame = ref<HTMLElement | null>(null)
// Fichier de klightspeed (EliteDangerousRegionMap, MIT) inséré tel quel : chaque région y est un path `Region_NN`.
const svg = ref('')
const failed = ref(false)
const view = ref<MapView>({ x: 0, y: 0, scale: 1 })
let drag: { pointerX: number; pointerY: number; x: number; y: number } | null = null
const dragging = ref(false)
// Côté du cadre en pixels : les repères gardent leur taille quel que soit le zoom.
const frameSize = ref(0)
const resizeObserver = new ResizeObserver(entries => { frameSize.value = entries[0].contentRect.width })

// Position à l'écran d'un point de la galaxie, selon le zoom et le déplacement.
function toPixels(x: number, z: number) {
  const point = galaxyToMap(x, z)
  const size = frameSize.value * view.value.scale
  return { left: view.value.x + point.left * size, top: view.value.y + point.top * size }
}

function toScreen(x: number, z: number) {
  const { left, top } = toPixels(x, z)
  return { left: `${left}px`, top: `${top}px` }
}

// Glissement animé vers une vue : centre en ligne droite, zoom régulier ; un geste de l'utilisateur l'interrompt.
let flight = 0

function flyTo(target: { left: number; top: number }, scale: number) {
  const start = centerOf(view.value, frameSize.value)
  const startScale = view.value.scale
  const startedAt = performance.now()
  const id = ++flight
  const step = (now: number) => {
    if (id !== flight) return
    const t = Math.min(1, (now - startedAt) / FLY_MS)
    const ease = 1 - (1 - t) ** 3
    const left = start.left + (target.left - start.left) * ease
    const top = start.top + (target.top - start.top) * ease
    view.value = centerOn(left, top, startScale * (scale / startScale) ** ease, frameSize.value)
    if (t < 1) requestAnimationFrame(step)
  }
  requestAnimationFrame(step)
}

function focus(x: number, z: number) {
  flyTo(galaxyToMap(x, z), FOCUS_SCALE)
}

function focusLandmark(landmark: Landmark) {
  focus(landmark.x, landmark.z)
}

// Région cliquée (numéro `Region_NN` du SVG) : surlignée sur la carte, détaillée à droite.
const selectedRegion = ref<number | null>(null)

function regionAt(clientX: number, clientY: number): number | null {
  const path = document.elementsFromPoint(clientX, clientY).find(element => element.id.startsWith('Region_'))
  return path ? Number(path.id.slice('Region_'.length)) : null
}

watch([selectedRegion, svg], async () => {
  await nextTick()
  const root = mapContent.value
  if (!root) return
  root.querySelectorAll('.region.selected').forEach(element => element.classList.remove('selected'))
  if (selectedRegion.value !== null) root.querySelector(`#Region_${String(selectedRegion.value).padStart(2, '0')}`)?.classList.add('selected')
})

// Le SVG est redessiné à l'échelle (viewBox) plutôt qu'agrandi : ses traits restent fins à tout zoom.
const mapContent = ref<HTMLElement | null>(null)
watch([view, frameSize, svg], async () => {
  await nextTick()
  const element = mapContent.value?.querySelector('svg')
  if (element && frameSize.value > 0) element.setAttribute('viewBox', toViewBox(view.value, frameSize.value, MAP_SIZE))
})

const markers = computed(() => LANDMARKS.map(landmark => ({ ...landmark, style: toScreen(landmark.x, landmark.z) })))
const here = computed(() => props.position ? { name: props.position.name, style: toScreen(props.position.x, props.position.z) } : null)
// Route du carrier : ligne, étapes, et prochain système mis en avant.
const carrierRoute = computed(() => {
  const steps = (props.carrier?.route ?? []).map(step => ({ ...step, ...toPixels(step.x, step.z) }))
  return { steps, line: steps.map(step => `${step.left},${step.top}`).join(' ') }
})
const carrierHere = computed(() => {
  const place = props.carrier?.position
  return place ? { name: place.name, style: toScreen(place.x, place.z) } : null
})
const carrierNext = computed(() => {
  const next = props.carrier?.next
  return next ? { name: next.name, style: toScreen(next.x, next.z) } : null
})
const bubble = computed(() => {
  const radius = lyToMap(BUBBLE_RADIUS_LY) * frameSize.value * view.value.scale
  if (radius < BUBBLE_MIN_RADIUS_PX) return null
  return { ...toScreen(0, 0), width: `${radius * 2}px`, height: `${radius * 2}px` }
})

onBeforeUnmount(() => {
  resizeObserver.disconnect()
  flight++
})

onMounted(async () => {
  if (frame.value) resizeObserver.observe(frame.value)
  try {
    const response = await fetch(regionMapUrl)
    if (!response.ok) throw new Error(String(response.status))
    svg.value = await response.text()
  } catch (e) {
    console.error('[GalaxyMap] Carte des régions introuvable', e)
    failed.value = true
  }
})

function zoomBy(factor: number, originX?: number, originY?: number) {
  const box = frame.value?.getBoundingClientRect()
  if (!box) return
  flight++
  view.value = zoomAt(view.value, view.value.scale * factor, originX ?? box.width / 2, originY ?? box.height / 2)
}

function onWheel(event: WheelEvent) {
  const box = frame.value?.getBoundingClientRect()
  if (!box) return
  zoomBy(event.deltaY < 0 ? ZOOM_STEP : 1 / ZOOM_STEP, event.clientX - box.left, event.clientY - box.top)
}

function onPointerDown(event: PointerEvent) {
  if (event.button !== 0) return
  flight++
  drag = { pointerX: event.clientX, pointerY: event.clientY, x: view.value.x, y: view.value.y }
  dragging.value = true
  frame.value?.setPointerCapture(event.pointerId)
}

function onPointerMove(event: PointerEvent) {
  if (!drag) return
  view.value = { ...view.value, x: drag.x + event.clientX - drag.pointerX, y: drag.y + event.clientY - drag.pointerY }
}

function onPointerUp(event: PointerEvent) {
  const moved = drag ? Math.hypot(event.clientX - drag.pointerX, event.clientY - drag.pointerY) : Infinity
  drag = null
  dragging.value = false
  if (event.type !== 'pointerup' || moved > CLICK_TOLERANCE_PX) return
  // Un clic hors des régions (bord noir) garde la région affichée.
  const region = regionAt(event.clientX, event.clientY)
  if (region !== null) selectedRegion.value = region
}

function resetView() {
  flyTo({ left: 0.5, top: 0.5 }, 1)
}
</script>

<template>
  <section class="card region-block">
    <header class="block-header">
      <h3><i class="mdi mdi-map-outline" aria-hidden="true" /> Régions galactiques</h3>
    </header>

    <div class="map-layout">
    <div class="map-column">
    <div class="zoom-controls" aria-label="Zoom">
      <button type="button" title="Zoom avant" @click="zoomBy(ZOOM_STEP)"><i class="mdi mdi-plus" /></button>
      <button type="button" title="Zoom arrière" @click="zoomBy(1 / ZOOM_STEP)"><i class="mdi mdi-minus" /></button>
      <button type="button" title="Vue d'ensemble" @click="resetView"><i class="mdi mdi-fit-to-screen-outline" /></button>
    </div>
    <div
      ref="frame"
      class="map-frame"
      :class="{ dragging }"
      @wheel.prevent="onWheel"
      @pointerdown="onPointerDown"
      @pointermove="onPointerMove"
      @pointerup="onPointerUp"
      @pointercancel="onPointerUp"
      @dblclick="resetView"
    >
      <p v-if="failed" class="map-message">Carte indisponible.</p>
      <p v-else-if="!svg" class="map-message">Chargement de la carte…</p>
      <div
        v-else
        ref="mapContent"
        class="map-content"
        v-html="svg"
      />
      <template v-if="svg">
        <div v-if="bubble" class="bubble" :style="bubble" title="La bulle : environ 150 al autour de Sol" />
        <div v-for="marker in markers" :key="marker.key" class="marker" :style="marker.style" :title="`${marker.label} · ${marker.detail}`">
          <i :class="['mdi', marker.icon]" aria-hidden="true" />
          <span>{{ marker.label }}</span>
        </div>
        <svg v-if="carrierRoute.steps.length" class="carrier-route" aria-hidden="true">
          <polyline :points="carrierRoute.line" />
          <circle v-for="(step, index) in carrierRoute.steps" :key="index" :cx="step.left" :cy="step.top" r="2.5" :class="{ done: step.done }" />
        </svg>
        <div v-if="carrierNext" class="marker carrier next" :style="carrierNext.style" :title="`Prochain saut du carrier : ${carrierNext.name}`">
          <i class="mdi mdi-target" aria-hidden="true" />
          <span>{{ carrierNext.name }}</span>
        </div>
        <div v-if="carrierHere" class="marker carrier" :style="carrierHere.style" :title="`Fleet carrier : ${carrierHere.name}`">
          <i class="mdi mdi-ferry" aria-hidden="true" />
        </div>
        <!-- Repère de position façon carte galactique du jeu : pyramide renversée au-dessus d'un point lumineux. -->
        <div v-if="here" class="marker here" :style="here.style" :title="`Tu es ici : ${here.name}`">
          <svg viewBox="0 0 20 34" width="20" height="34" aria-hidden="true">
            <polygon points="2,2 18,2 11,26 9,26" class="pin-body" />
            <polygon points="2,2 18,2 14,6 6,6" class="pin-top" />
            <circle cx="10" cy="29" r="3.2" class="pin-glow" />
          </svg>
        </div>
      </template>
    </div>

    </div>

    <!-- Points d'intérêt : un clic centre la carte dessus ; le détail est au survol. -->
    <ul class="poi-list">
      <li v-if="position">
        <button type="button" class="poi here" :title="position.name" @click="focus(position.x, position.z)">
          <i class="mdi mdi-map-marker-down" aria-hidden="true" />
          <span class="poi-text">Ma position</span>
        </button>
      </li>
      <li v-if="carrier?.position">
        <button type="button" class="poi carrier" :title="carrier.position.name" @click="focus(carrier.position.x, carrier.position.z)">
          <i class="mdi mdi-ferry" aria-hidden="true" />
          <span class="poi-text">Fleet carrier</span>
        </button>
      </li>
      <li v-if="carrier?.next">
        <button type="button" class="poi carrier" :title="`Prochain saut du carrier : ${carrier.next.name}`" @click="focus(carrier.next.x, carrier.next.z)">
          <i class="mdi mdi-target" aria-hidden="true" />
          <span class="poi-text">{{ carrier.next.name }}</span>
        </button>
      </li>
      <li v-for="landmark in LANDMARKS" :key="landmark.key">
        <button type="button" class="poi" :title="landmark.detail" @click="focusLandmark(landmark)">
          <i :class="['mdi', landmark.icon]" aria-hidden="true" />
          <span class="poi-text">{{ landmark.label }}</span>
        </button>
      </li>
    </ul>

    <div class="detail-column">
      <div class="detail-scroll">
      <RegionDetailPanel
        v-if="selectedRegion !== null"
        :region-id="selectedRegion"
        @focus="focusLandmark"
        @close="selectedRegion = null"
      />
      <p v-else class="detail-hint">Clique sur une région pour voir ses points d'intérêt et les espèces qui y poussent ou non.</p>
      </div>
    </div>
    </div>

    <p class="credit">
      Molette pour zoomer, glisser pour se déplacer, double-clic pour revenir à la vue d'ensemble.
      Carte : <a href="https://github.com/klightspeed/EliteDangerousRegionMap" target="_blank" rel="noopener">klightspeed/EliteDangerousRegionMap</a> (MIT).
    </p>
  </section>
</template>

<style lang="scss" scoped>
.region-block {
  // Vert : ressort sur l'orangé de la carte ; le bleu reste au commandant.
  --landmark-color: #6dff9e;
  --here-color: #5fd4ff;
  --carrier-color: #e08bff;

  display: flex;
  flex-direction: column;
  gap: 0.75rem;
}

// Points d'intérêt à gauche, carte de taille fixe, détail de la région dans le reste : la carte ne bouge pas quand il s'ouvre.
.map-layout {
  // Toute la carte visible sans défiler : hauteur de la fenêtre moins l'en-tête, les onglets et le pied de page.
  --map-height: max(20rem, calc(100vh - 22rem));

  display: grid;
  grid-template-columns: 9rem min(var(--map-height), calc(100% - 9rem - 26rem - 2rem)) minmax(0, 1fr);
  align-items: start;
  gap: 1rem;
}

.map-column {
  grid-column: 2;
  grid-row: 1;
  display: flex;
  flex-direction: column;
  gap: 0.4rem;
}

// Le détail s'arrête au bas de la carte et défile seul : la page ne s'allonge pas.
.detail-column {
  grid-column: 3;
  grid-row: 1;
  align-self: stretch;
  position: relative;
  min-width: 0;
}

.detail-scroll {
  position: absolute;
  inset: 0;
  overflow-y: auto;
  padding-right: 0.35rem;
  scrollbar-width: thin;
  scrollbar-color: var(--pico-muted-border-color) transparent;
}

.detail-hint {
  margin: 0;
  font-size: 0.8rem;
  color: var(--pico-muted-color);
}

.poi-list {
  // À gauche de la carte.
  grid-column: 1;
  grid-row: 1;
  display: flex;
  flex-direction: column;
  gap: 0.1rem;
  margin: 0;
  padding: 0;

  li { list-style: none; margin: 0; }
}

.poi {
  display: flex;
  align-items: center;
  gap: 0.4rem;
  width: 100%;
  margin: 0;
  padding: 0.2rem 0.4rem;
  text-align: left;
  color: inherit;
  background: transparent;
  border: 1px solid transparent;
  border-radius: var(--pico-border-radius);

  &:hover { border-color: var(--pico-muted-border-color); background: var(--pico-card-sectioning-background-color); }

  i { font-size: 0.95rem; line-height: 1; color: var(--landmark-color); }
  &.here i { color: var(--here-color); }
  &.carrier i { color: var(--carrier-color); }
}

.poi-text {
  min-width: 0;
  overflow: hidden;
  font-size: 0.8rem;
  text-overflow: ellipsis;
  white-space: nowrap;
}

// Écran étroit : la liste passe sous la carte.
@media (max-width: 900px) {
  .map-layout { grid-template-columns: minmax(0, 1fr); }
  .map-layout .map-column { grid-column: 1; grid-row: 1; width: min(100%, var(--map-height)); margin: 0 auto; }
  .map-layout .poi-list { grid-column: 1; grid-row: 2; }
  .map-layout .detail-column { grid-column: 1; grid-row: 3; }
  .map-layout .detail-scroll { position: static; overflow: visible; padding-right: 0; }
}

.block-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;

  h3 { margin: 0; font-size: 1.05rem; }
}

.zoom-controls {
  display: flex;
  justify-content: flex-end;
  gap: 0.25rem;
  margin: 0;

  button {
    margin: 0;
    padding: 0.2rem 0.5rem;
    font-size: 1rem;
    color: inherit;
    background: transparent;
    border: 1px solid var(--pico-muted-border-color);
  }
}

.map-frame {
  position: relative;
  width: 100%;
  aspect-ratio: 1;
  margin: 0;
  overflow: hidden;
  background: #101010;
  border-radius: var(--pico-border-radius);
  cursor: grab;
  touch-action: none;
  user-select: none;

  &.dragging { cursor: grabbing; }
}

.map-content {
  width: 100%;
  height: 100%;

  :deep(svg) {
    display: block;
    width: 100%;
    height: 100%;
  }

  // Traits fins quel que soit le zoom ; la région survolée s'entoure.
  :deep(:is(path, line, circle, polyline, polygon, rect)) { vector-effect: non-scaling-stroke; }
  :deep(.region.selected) {
    fill-opacity: 45%;
    stroke: #fff;
    stroke-width: 2px;
  }
  :deep(.region:hover) {
    stroke: #ffb347;
    stroke-width: 3px;
  }
  :deep(text) { pointer-events: none; }
}

.marker {
  position: absolute;
  display: flex;
  align-items: center;
  gap: 0.2rem;
  // Le point exact est le centre de l'icône.
  transform: translate(-0.5rem, -50%);
  font-size: 0.75rem;
  line-height: 1;
  color: #fff;
  white-space: nowrap;
  text-shadow: 0 0 3px #000, 0 0 3px #000;
  pointer-events: auto;

  i { width: 1rem; font-size: 1rem; text-align: center; color: var(--landmark-color); }

  &.carrier i { color: var(--carrier-color); }
  &.carrier.next { font-weight: 600; }

  // Le point lumineux, en bas du repère, est la position exacte.
  &.here {
    transform: translate(-50%, -29px);
    filter: drop-shadow(0 0 4px var(--here-color));

    .pin-body { fill: var(--here-color); fill-opacity: 0.85; }
    .pin-top { fill: #0b2a33; }
    .pin-glow { fill: #e8fbff; filter: drop-shadow(0 0 3px var(--here-color)); }
  }
}

.carrier-route {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
  pointer-events: none;

  polyline { fill: none; stroke: var(--carrier-color); stroke-width: 1.5; stroke-opacity: 0.8; }
  circle { fill: var(--carrier-color); }
  circle.done { fill-opacity: 0.4; }
}

.bubble {
  position: absolute;
  transform: translate(-50%, -50%);
  border: 1px dashed #5fd4ff;
  border-radius: 50%;
  background: rgb(95 212 255 / 8%);
  pointer-events: none;
}

.map-message {
  position: absolute;
  inset: 0;
  display: grid;
  place-items: center;
  margin: 0;
  color: var(--pico-muted-color);
}

.credit {
  margin: 0;
  font-size: 0.8rem;
  color: var(--pico-muted-color);
}
</style>
