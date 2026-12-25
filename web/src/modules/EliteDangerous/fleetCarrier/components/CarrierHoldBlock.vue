<script setup lang="ts">
import { computed } from 'vue'
import type { CarrierFuel, CarrierPosition, CarrierStatus } from '../types/fleetCarrier.types'
import { formatMoment } from '../utils/carrierDates'
import { formatTonnes } from '../utils/carrierRoute'

// Réservoir de tritium et place en soute.
const props = defineProps<{
  fuel: CarrierFuel | null
  status: CarrierStatus | null
  position: CarrierPosition | null
}>()

const TANK_TONNES = 1000

// Relevé d'avant le dernier saut, sans estimation possible : le réservoir réel est plus bas.
const outdated = computed(() => props.fuel !== null && !props.fuel.estimated && props.position !== null && props.fuel.at < props.position.at)

const DOCKING_LABELS: Record<string, string> = {
  all: 'Tout le monde',
  none: 'Personne',
  friends: 'Amis',
  squadron: 'Escadron',
  squadronfriends: 'Escadron et amis',
}

const rows = computed(() => {
  const status = props.status
  if (!status) return []
  return [
    { label: 'Place libre', value: formatTonnes(status.freeSpace), important: true },
    { label: 'Marchandises', value: formatTonnes(status.cargo), important: true },
    ...(status.holdTritium ? [{ label: 'dont tritium', value: formatTonnes(status.holdTritium), important: false }] : []),
    { label: "Réservé aux ordres d'achat", value: formatTonnes(status.reservedSpace), important: false },
    { label: 'Services et packs', value: formatTonnes(status.totalCapacity - status.freeSpace - status.cargo - status.reservedSpace), important: false },
    { label: 'Capacité', value: formatTonnes(status.totalCapacity), important: false },
    { label: 'Appontage', value: status.dockingAccess ? DOCKING_LABELS[status.dockingAccess] ?? status.dockingAccess : '—', important: false },
  ]
})
</script>

<template>
  <section class="card">
    <h4><i class="mdi mdi-gas-station" aria-hidden="true" />Tritium et soute</h4>
    <template v-if="fuel">
      <div class="tank">
        <span>Réservoir</span>
        <strong class="tonnes">{{ fuel.estimated ? '≈ ' : '' }}{{ formatTonnes(fuel.tonnes) }} / {{ formatTonnes(TANK_TONNES) }}</strong>
      </div>
      <progress :value="fuel.tonnes" :max="TANK_TONNES" aria-label="Réservoir de tritium" />
      <p class="muted">
        <template v-if="fuel.estimated">Estimé après saut ; dernier relevé</template>
        <template v-else>Relevé</template>
        le {{ formatMoment(fuel.at) }}<template v-if="outdated">, avant le dernier saut</template>.
      </p>
    </template>
    <p v-else class="muted">Réservoir encore jamais lu.</p>
    <ul v-if="rows.length" class="rows">
      <li v-for="row in rows" :key="row.label"><span>{{ row.label }}</span><component :is="row.important ? 'strong' : 'span'">{{ row.value }}</component></li>
    </ul>
  </section>
</template>

<style lang="scss" scoped>
.tank { display: flex; align-items: baseline; justify-content: space-between; font-size: 0.85rem; font-variant-numeric: tabular-nums; }
.tonnes { font-size: 1.1rem; }
progress { margin: 0.4rem 0; }
p { margin: 0 0 0.5rem; }
</style>
