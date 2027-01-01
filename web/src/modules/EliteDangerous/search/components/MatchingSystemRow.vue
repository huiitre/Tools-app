<script setup lang="ts">
import { computed } from 'vue'
import { formatRelativeTime } from '@/utils/formatRelativeTime'
import { useSystemSearchStore } from '../store/systemSearch.store'
import type { MatchingSystem } from '../types/search.types'
import { allegianceLabel, economyLabel, factionStateLabel, governmentLabel, securityLabel } from '../utils/systemChoices'
import SystemRow from './SystemRow.vue'

const props = defineProps<{ system: MatchingSystem }>()
const store = useSystemSearchStore()

const details = computed(() => {
  const { allegiance, factionState, population, economy, government, security } = props.system
  return [
    allegiance && allegianceLabel(allegiance),
    factionState && factionStateLabel(factionState),
    population > 0 ? `${population.toLocaleString('fr-FR')} habitants` : 'inhabité',
    economy && economy !== 'None' && economyLabel(economy),
    government && government !== 'None' && governmentLabel(government),
    population > 0 && security && `sécurité ${securityLabel(security).toLowerCase()}`,
  ].filter(Boolean).join(' · ')
})
</script>

<template>
  <SystemRow :system="system" :checked="store.chosen.has(system.id64)" @choose="store.chooseSystem(system, $event)">
    <div class="details" :title="system.controllingFaction ? `Contrôlé par ${system.controllingFaction}` : undefined">
      <span>{{ details }}</span>
      <span v-if="system.needsPermit" class="lacking">permis requis</span>
      <span v-if="system.updatedAt" class="age">relevé {{ formatRelativeTime(system.updatedAt) }}</span>
    </div>
  </SystemRow>
</template>

<style lang="scss" scoped>
@use '../../engineering/components/engineering.scss';

.details { display: flex; flex-wrap: wrap; gap: 0.2rem 0.7rem; padding: 0.15rem 0 0.15rem 1.5rem; color: var(--pico-muted-color); font-size: 0.78rem; }
.age { margin-left: auto; font-size: 0.75rem; }
</style>
