<script setup lang="ts">
import { computed, ref } from 'vue'
import { useOverlayContent } from '@/modules/Core/Overlay/composables/useOverlayContent'
import { formatLy } from '@/modules/EliteDangerous/fleetCarrier/utils/carrierRoute'
import StarDots from '@/modules/EliteDangerous/system/components/StarDots.vue'
import type { ItineraryStepLocation, ItineraryTrackedNext, ItineraryTrackedSystem, ItineraryTrackedTravel } from '../types/itinerary.types'
import { starRisk, starWords } from '../utils/travelStar'
import { bodyShortName } from '../utils/itineraryRoute'
import { formatPrice } from '../utils/itineraryFormat'

const props = defineProps<{
  active: boolean
  stepIndex: number
  stepCount: number
  previous: string | null
  current: ItineraryTrackedSystem | null
  next: ItineraryTrackedNext | null
  travel: ItineraryTrackedTravel | null
  // Couleur du thème de Tools.
  accent: string
}>()

const dots = computed(() => (props.travel?.stars ?? []).map(star => (
  { id64: star.id64, risk: starRisk(star), title: [star.name, ...starWords(star)].join(' · ') }
)))

const COPIED_FEEDBACK_MS = 1200

const LOCATION_LABELS: Record<ItineraryStepLocation, string> = {
  here: 'Actuel',
  elsewhere: 'Hors itinéraire',
  unknown: 'Position inconnue',
}

const { emit, copy } = useOverlayContent()
const copiedName = ref<string | null>(null)
let copiedTimer: ReturnType<typeof setTimeout> | null = null

function copyName(name: string) {
  copy(name)
  copiedName.value = name
  if (copiedTimer) clearTimeout(copiedTimer)
  copiedTimer = setTimeout(() => { copiedName.value = null }, COPIED_FEEDBACK_MS)
}

function toggleBody(bodyId: number, checked: boolean) {
  emit('toggle-body', { stepIndex: props.stepIndex, bodyId, checked })
}

function formatDistance(ls: number): string {
  return `${Math.round(ls).toLocaleString('fr-FR')} ls`
}
</script>

<template>
  <div class="itinerary-overlay" :style="{ '--accent': accent }">
    <button
      type="button"
      class="status"
      :class="{ active }"
      :title="active ? 'Arrêter le suivi' : 'Reprendre le suivi'"
      @click="emit('toggle-tracking')"
    >
      <span class="dot" />
      {{ active ? 'Suivi actif' : 'Suivi inactif' }}
    </button>

    <div v-if="previous" class="system previous">
      <button class="system-name" title="Copier le nom du système" @click="copyName(previous)">{{ previous }}</button>
      <span class="tag">{{ copiedName === previous ? 'Copié' : 'Précédent' }}</span>
    </div>

    <div v-if="current" class="system current" :class="current.location">
      <button class="system-name" title="Copier le nom du système" @click="copyName(current.name)">{{ current.name }}</button>
      <span class="tag">{{ copiedName === current.name ? 'Copié' : LOCATION_LABELS[current.location] }}</span>
    </div>

    <div v-if="current?.bodies.length" class="bodies">
      <label v-for="body in current.bodies" :key="body.id64" class="body" :class="{ done: body.done }">
        <input
          type="checkbox"
          :checked="body.done"
          @change="toggleBody(body.id64, ($event.target as HTMLInputElement).checked)"
        />
        <span class="body-label">{{ bodyShortName(current.name, body.name) }}</span>
        <span v-if="body.subtype" class="body-subtype">{{ body.subtype }}</span>
        <span class="body-distance">{{ formatDistance(body.distance) }}</span>
      </label>
    </div>

    <!-- Avant de sauter : le plein d'abord, la surcharge ensuite. -->
    <template v-if="next">
      <div v-if="current?.travel?.refuel" class="hint refuel">Plein à faire</div>
      <div v-if="current?.travel?.neutron" class="hint neutron">Neutrons : surcharger</div>
    </template>

    <template v-if="current?.trade">
      <div class="hint station">{{ current.trade.station }}</div>
      <div v-for="goods in current.trade.sell" :key="`sell-${goods.name}`" class="hint task">
        <span class="sell">Vendre</span> {{ goods.name }}
        <span class="detail">{{ formatPrice(goods.price) }}</span>
      </div>
      <div v-for="goods in current.trade.buy" :key="`buy-${goods.name}`" class="hint task">
        <span class="buy">Acheter</span> {{ goods.name }}
        <span class="detail"><template v-if="goods.amount">{{ goods.amount }} t · </template>{{ formatPrice(goods.price) }}</span>
      </div>
    </template>

    <template v-if="current?.engineer">
      <div class="hint station">{{ current.engineer.name }}</div>
      <div v-for="(work, index) in current.engineer.works" :key="index" class="hint task">
        {{ work.module }}
        <span class="detail">{{ work.name }}<template v-if="work.grade"> G{{ work.grade }}</template></span>
      </div>
    </template>

    <div class="system next">
      <button v-if="next" class="system-name" title="Copier le nom du système" @click="copyName(next.name)">{{ next.name }}</button>
      <span v-else class="finished">Fin de la route</span>
      <span v-if="next" class="tag">{{ copiedName === next.name ? 'Copié' : 'Suivant' }}</span>
    </div>

    <div v-if="next?.travel" class="hint">
      <span v-for="word in starWords(next.travel)" :key="word" :class="{ neutron: word === 'Neutrons' }">{{ word }}</span>
      <span v-if="next.distance" class="detail">{{ formatLy(Math.round(next.distance)) }}</span>
    </div>

    <div v-if="travel" class="progress travel">
      <StarDots :dots="dots" />
      <span>{{ Math.min(stepIndex, stepCount - 1) }} / {{ stepCount - 1 }} · reste {{ formatLy(Math.round(travel.remainingLy)) }}</span>
    </div>
    <div v-else class="progress">
      {{ Math.min(stepIndex, stepCount) }} / {{ stepCount }}<template v-if="next?.jumps"> · {{ next.jumps }} saut{{ next.jumps > 1 ? 's' : '' }}</template>
    </div>
  </div>
</template>

<style lang="scss" scoped>
// Accent du thème éclairci : lisible sur le fond sombre de l'overlay, quel que soit le thème.
.itinerary-overlay {
  --overlay-accent-text: color-mix(in srgb, var(--accent) 65%, white);
  display: flex;
  flex-direction: column;
  gap: 3px;
  min-width: 260px;
  min-height: 0;

  > * { flex-shrink: 0; }
}

// Place comptée (overlay collé) : seule la liste des planètes défile, le système suivant reste visible.
.bodies {
  display: flex;
  flex-direction: column;
  flex-shrink: 1;
  gap: 3px;
  min-height: 20px;
  overflow-y: auto;
}

// Bouton sans apparence propre : même rendu que le texte d'avant, cliquable.
.status {
  display: flex;
  align-self: flex-start;
  align-items: center;
  gap: 0.4rem;
  width: auto;
  margin: 0;
  padding: 0;
  background: none;
  border: none;
  box-shadow: none;
  color: #999;
  font: inherit;
  font-size: 11px;
  cursor: pointer;

  &.active .dot { background: #3ecf8e; }
}

.dot {
  width: 8px;
  height: 8px;
  border-radius: 50%;
  background: #e5484d;
}

.system {
  display: flex;
  align-items: baseline;
  gap: 0.75rem;
}

.system-name {
  margin: 0;
  padding: 0;
  width: auto;
  background: none;
  border: none;
  color: inherit;
  font: inherit;
  cursor: copy;

  &:hover { text-decoration: underline; }
}

.tag {
  margin-left: auto;
  color: #999;
  font-size: 11px;
}

.previous {
  opacity: 0.6;

  .system-name { text-decoration: line-through; }
}

.current {
  .system-name { color: var(--overlay-accent-text); font-weight: 600; }
  &.here .tag { color: #3ecf8e; }
  &.elsewhere .tag { color: var(--overlay-accent-text); font-weight: 600; }
}

.next {
  margin-top: 3px;

  .system-name { font-weight: 600; }
}

.finished { color: #3ecf8e; }

.body {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  margin: 0;
  width: auto;
  color: inherit;
  cursor: pointer;

  &.done { opacity: 0.45; text-decoration: line-through; }
}

.body input {
  margin: 0;
  width: 14px;
  height: 14px;
  cursor: pointer;
}

.body-label { font-weight: 600; }
.body-subtype { color: #aaa; font-size: 12px; }
.body-distance { color: #999; font-size: 12px; }

.hint {
  display: flex;
  gap: 0.5rem;
  // En retrait du système, comme ce qui s'y fait.
  padding-left: 12px;
  font-size: 12px;

  .detail { margin-left: auto; color: #999; }
  .sell   { color: #3ecf8e; }
  .buy    { color: #6cc0ee; }

  .neutron, &.neutron { color: #6cc0ee; }
  &.refuel  { color: #ff9f2e; font-size: 14px; font-weight: 700; }
  &.station { font-weight: 600; }
  &.task    { padding-left: 24px; }
}

.progress { color: #777; font-size: 11px; }

.travel {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
  margin-top: 3px;
  color: #999;
}
</style>
