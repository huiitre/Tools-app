<script setup lang="ts">
import { computed } from 'vue'
import { formatCredits } from '@/modules/EliteDangerous/shared/utils/formatCredits'
import type { ServiceUpkeep } from '../types/fleetCarrier.types'

// Entretien hebdomadaire, service par service.
const props = defineProps<{
  services: ServiceUpkeep[]
  weeklyUpkeep: number | null
}>()

const paid = computed(() => props.services.filter(service => service.weeklyCost > 0))
const servicesCost = computed(() => paid.value.reduce((total, service) => total + service.weeklyCost, 0))
const included = computed(() => props.services.filter(service => service.weeklyCost === 0).map(service => service.label).join(', '))
</script>

<template>
  <section class="card">
    <h4><i class="mdi mdi-wrench" aria-hidden="true" />Entretien par semaine</h4>
    <p v-if="weeklyUpkeep === null" class="muted">Services encore jamais lus.</p>
    <template v-else>
      <ul class="rows">
        <li><span>Carrier</span><span>{{ formatCredits(weeklyUpkeep - servicesCost) }}</span></li>
        <li v-for="service in paid" :key="service.role">
          <span>{{ service.label }} <small v-if="service.suspended" class="muted">suspendu</small></span>
          <span>{{ formatCredits(service.weeklyCost) }}</span>
        </li>
        <li class="total"><strong>Total</strong><strong>{{ weeklyUpkeep.toLocaleString('fr-FR') }} cr</strong></li>
      </ul>
      <small v-if="included" class="muted">Sans coût : {{ included }}.</small>
    </template>
  </section>
</template>

<style lang="scss" scoped>
.total { font-size: 0.95rem; }
</style>
