<script setup lang="ts">
import { computed } from 'vue'
import { useBodySearchStore } from '../store/bodySearch.store'
import { bodyKey, useVisitsStore } from '../store/visits.store'
import type { FoundBody, FoundSystem } from '../types/search.types'
import SystemRow from './SystemRow.vue'
import { atmosphereLabel, subtypeLabel, volcanismLabel } from '../utils/bodyChoices'

const props = defineProps<{ system: FoundSystem }>()
const store = useBodySearchStore()
const visits = useVisitsStore()

const chosenCount = computed(() => props.system.bodies.filter(body => isChosen(body)).length)
const isChosen = (body: FoundBody) => store.chosen.has(bodyKey(props.system.id64, body.bodyId))
const footfall = (body: FoundBody) => store.footfalls.get(bodyKey(props.system.id64, body.bodyId))
const checked = (event: Event) => (event.target as HTMLInputElement).checked
const number = (value: number, digits = 0) => value.toLocaleString('fr-FR', { maximumFractionDigits: digits })

// Le nom d'un astre reprend celui de son système : seule la fin le distingue.
const shortName = (body: FoundBody) => body.name.startsWith(`${props.system.name} `) ? body.name.slice(props.system.name.length + 1) : body.name

function details(body: FoundBody): string {
  return [
    subtypeLabel(body.subtype),
    body.atmosphere && atmosphereLabel(body.atmosphere),
    body.temperature !== null && `${number(body.temperature, 1)} K`,
    body.gravity !== null && `${number(body.gravity, 2)} g`,
    `${number(body.distanceToArrival)} ls`,
    body.biologicalSignals > 0 && `${body.biologicalSignals} bio`,
    body.volcanism && body.volcanism !== 'No volcanism' && volcanismLabel(body.volcanism),
  ].filter(Boolean).join(' · ')
}
</script>

<template>
  <SystemRow
    :system="system"
    :checked="chosenCount === system.bodies.length"
    :partly="chosenCount > 0 && chosenCount < system.bodies.length"
    @choose="store.chooseSystem(system, $event)"
  >
    <label v-for="body in system.bodies" :key="body.bodyId" class="body">
      <input type="checkbox" :checked="isChosen(body)" @change="store.chooseBody(system.id64, body.bodyId, checked($event))">
      <span class="planet">{{ shortName(body) }}</span>
      <span class="details">{{ details(body) }}</span>
      <span class="marks">
        <span v-if="visits.hasSampled(system.id64, body.bodyId)" class="lacking">déjà prélevée</span>
        <span v-else-if="visits.hasScanned(system.id64, body.bodyId)" class="lacking">déjà scannée</span>
        <span v-if="footfall(body) === false" class="ready">×5, jamais foulée</span>
        <span v-else-if="footfall(body)" class="lacking">déjà foulée</span>
        <span v-else-if="footfall(body) === null">×5 inconnu</span>
      </span>
    </label>
  </SystemRow>
</template>

<style lang="scss" scoped>
@use '../../engineering/components/engineering.scss';

label { margin: 0; font-size: inherit; }
input[type='checkbox'] { width: 1rem; height: 1rem; margin: 0 0.5rem 0 0; }

.body {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  padding: 0.15rem 0 0.15rem 1.5rem;
}

.planet { min-width: 4.5rem; }
.details { color: var(--pico-muted-color); font-size: 0.78rem; }
.marks { display: flex; gap: 0.7rem; margin-left: auto; padding-left: 0.7rem; color: var(--pico-muted-color); font-size: 0.75rem; }
</style>
