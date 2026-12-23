<script setup lang="ts">
import { computed, onBeforeUnmount, ref } from 'vue'
import { useOverlayContent } from '@/modules/Core/Overlay/composables/useOverlayContent'
import { useCarrierJump } from '../composables/useCarrierJump'
import type { CarrierOverlayState } from '../types/fleetCarrier.types'
import { formatCountdown, jumpTarget, PHASE_COLORS } from '../utils/carrierJump'
import { formatTonnes } from '../utils/carrierRoute'
import TritiumWarning from './TritiumWarning.vue'

// Bloc de l'overlay « Système courant » : où est le carrier, puis son saut et le système à copier.
// Sans itinéraire, il ne se montre que le temps d'un saut.
const props = defineProps<{ carrier: CarrierOverlayState }>()

const COPIED_FEEDBACK_MS = 1200

const { copy } = useOverlayContent()
const progress = useCarrierJump(() => props.carrier.jump, () => props.carrier.position)
const target = computed(() => jumpTarget(progress.value.phase, props.carrier.jump, props.carrier.next?.step.systemName ?? null))
const visible = computed(() => props.carrier.next !== null || progress.value.remainingMs !== null)

const copied = ref(false)
let timer: ReturnType<typeof setTimeout> | null = null

function copyName(name: string) {
  copy(name)
  copied.value = true
  if (timer) clearTimeout(timer)
  timer = setTimeout(() => { copied.value = false }, COPIED_FEEDBACK_MS)
}

onBeforeUnmount(() => { if (timer) clearTimeout(timer) })
</script>

<template>
  <div v-if="visible" class="carrier-overlay" :style="{ '--phase-color': PHASE_COLORS[progress.phase] }">
    <span class="title">Fleet carrier</span>
    <div class="line">
      <strong>{{ carrier.position?.systemName ?? 'Position inconnue' }}</strong>
      <span class="detail">
        <template v-if="carrier.stepNumber !== null">Étape {{ carrier.stepNumber }} / {{ carrier.stepCount }}</template>
        <template v-if="carrier.stepNumber !== null && carrier.fuel"> · </template>
        <template v-if="carrier.fuel">{{ carrier.fuel.estimated ? '≈ ' : '' }}{{ formatTonnes(carrier.fuel.tonnes) }}</template>
      </span>
    </div>
    <div class="line">
      <span class="label"><i class="mdi mdi-ferry" aria-hidden="true" /> {{ target.label }}</span>
      <button v-if="target.systemName" type="button" title="Copier le nom du système" @click="copyName(target.systemName)">
        {{ target.systemName }} <i :class="['mdi', copied ? 'mdi-check' : 'mdi-content-copy']" aria-hidden="true" />
      </button>
      <strong v-if="progress.remainingMs !== null" class="countdown">{{ formatCountdown(progress.remainingMs) }}</strong>
    </div>
    <TritiumWarning :next="carrier.next" :fuel="carrier.fuel" />
  </div>
</template>

<style lang="scss" scoped>
.carrier-overlay {
  display: flex;
  flex-direction: column;
  gap: 3px;
  flex: none;
  margin-bottom: 4px;
  padding-bottom: 8px;
  // Plus marqué que les autres traits : le carrier est à part du système courant.
  border-bottom: 2px solid rgba(255, 255, 255, 0.35);
}

// À la hauteur de l'icône et du cadenas de la fenêtre.
.title {
  margin-bottom: 4px;
  color: #999;
  font-size: 0.8em;
  font-weight: 600;
  letter-spacing: 0.06em;
  text-transform: uppercase;
}

.line {
  display: flex;
  align-items: baseline;
  gap: 0.4rem;
  white-space: nowrap;
}

strong { font-weight: 600; }

.label .mdi, .countdown { color: var(--phase-color); }

button {
  width: auto;
  min-width: 0;
  margin: 0;
  padding: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  background: none;
  border: none;
  color: inherit;
  font: inherit;
  font-weight: 600;
  cursor: copy;

  .mdi { color: #999; font-size: 0.85em; }
  &:hover { text-decoration: underline; }
}

.countdown { margin-left: auto; font-variant-numeric: tabular-nums; }

.detail {
  margin-left: auto;
  color: #999;
  font-size: 0.8em;
}
</style>
