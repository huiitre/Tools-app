<script setup lang="ts">
import { computed } from 'vue'
import { formatCredits } from '@/modules/EliteDangerous/shared/utils/formatCredits'
import { shipTypeLabel } from '@/modules/EliteDangerous/ship/utils/shipNames'
import type { CarrierShips } from '../types/fleetCarrier.types'
import { formatMoment } from '../utils/carrierDates'

// Vaisseaux rangés à bord, le piloté non compris.
const props = defineProps<{ ships: CarrierShips | null }>()

const sorted = computed(() => [...(props.ships?.ships ?? [])].sort((a, b) => shipTypeLabel(a.type).localeCompare(shipTypeLabel(b.type), 'fr')))
</script>

<template>
  <section class="card">
    <h4><i class="mdi mdi-rocket-launch" aria-hidden="true" />Vaisseaux à bord<template v-if="ships"> ({{ ships.ships.length }})</template></h4>
    <p v-if="!ships" class="muted">Encore jamais lus : ouvre un chantier naval en jeu.</p>
    <template v-else>
      <p v-if="sorted.length === 0" class="muted">Aucun vaisseau rangé à bord.</p>
      <ul v-else class="rows">
        <li v-for="ship in sorted" :key="ship.shipId">
          <span>{{ shipTypeLabel(ship.type) }} <small v-if="ship.name" class="muted">{{ ship.name }}</small></span>
          <span v-if="ship.value !== null" title="Valeur">{{ formatCredits(ship.value) }}</span>
        </li>
      </ul>
      <small class="muted">Relevé le {{ formatMoment(ships.at) }}, vaisseau piloté non compris.</small>
    </template>
  </section>
</template>
