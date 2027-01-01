<script setup lang="ts">
import { storeToRefs } from 'pinia'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { useSystemSearchStore } from '../store/systemSearch.store'
import {
  ALLEGIANCES, ECONOMIES, FACTION_STATES, GOVERNMENTS, SECURITIES, allegianceLabel, economyLabel, factionStateLabel, governmentLabel, securityLabel,
} from '../utils/systemChoices'
import ChoicePicker from './ChoicePicker.vue'
import RangeField from './RangeField.vue'
import SystemNameField from './SystemNameField.vue'

const emit = defineEmits<{ search: [] }>()
const store = useSystemSearchStore()
const navigation = useNavigationStore()
const { criteria } = storeToRefs(store)
</script>

<template>
  <form class="criteria" @submit.prevent="emit('search')">
    <div class="fields">
      <label>
        Départ
        <SystemNameField v-model="criteria.origin" :placeholder="navigation.currentSystem?.name ?? 'Nom du système'" />
        <small v-if="navigation.currentSystem">Vide : ta position</small>
      </label>
      <label>
        Arrivée <small>(facultative)</small>
        <SystemNameField v-model="criteria.destination" placeholder="Nom du système" />
      </label>
      <label>
        {{ criteria.destination ? 'Écart à la ligne droite' : 'Rayon' }} <small>(al)</small>
        <input v-model.number="criteria.radius" type="number" min="1" max="10000" step="any" required>
      </label>
      <label title="L'état d'un système change souvent : un relevé trop ancien peut être faux">
        Relevé depuis moins de <small>(jours)</small>
        <input v-model.number="criteria.maxAgeDays" type="number" min="1" max="3650" step="1">
      </label>
    </div>

    <div class="pickers">
      <ChoicePicker v-model="criteria.allegiances" label="Allégeance" :choices="ALLEGIANCES" :label-of="allegianceLabel" empty="Toutes" />
      <ChoicePicker v-model="criteria.factionStates" label="État de la faction qui contrôle le système" :choices="FACTION_STATES" :label-of="factionStateLabel" empty="Tous les états" />
    </div>

    <div class="fields">
      <RangeField v-model="criteria.population" label="Population" unit="habitants" />
    </div>

    <details>
      <summary>Plus de critères</summary>
      <div class="pickers">
        <ChoicePicker v-model="criteria.economies" label="Économie principale" :choices="ECONOMIES" :label-of="economyLabel" empty="Toutes" />
        <ChoicePicker v-model="criteria.governments" label="Gouvernement" :choices="GOVERNMENTS" :label-of="governmentLabel" empty="Tous" />
        <ChoicePicker v-model="criteria.securities" label="Sécurité" :choices="SECURITIES" :label-of="securityLabel" empty="Toutes" />
      </div>
    </details>

    <div class="actions">
      <button type="submit" :aria-busy="store.searching" :disabled="store.searching">Rechercher</button>
      <button type="button" class="plain" @click="store.clearCriteria">Tout effacer</button>
    </div>
  </form>
</template>

<style lang="scss" scoped>
.criteria { display: grid; gap: 0.9rem; margin: 0; }
.fields { display: grid; grid-template-columns: repeat(auto-fill, minmax(12rem, 1fr)); gap: 0.6rem 0.9rem; align-items: start; }
.pickers { display: grid; gap: 0.7rem; }

label {
  margin: 0;
  color: var(--pico-muted-color);
  font-size: 0.75rem;

  > input { height: 2rem; margin: 0.25rem 0 0; padding: 0 0.6rem; font-size: 0.8rem; }
  > small:last-child { display: block; margin-top: 0.15rem; font-size: 0.7rem; }
}

details { margin: 0; padding: 0; border: 0; }
details .fields { margin-bottom: 0.7rem; }
summary { width: fit-content; margin-bottom: 0.6rem; color: var(--pico-muted-color); font-size: 0.8rem; }

.actions { display: flex; align-items: center; gap: 0.5rem; }
.actions button { width: auto; margin: 0; padding: 0.4rem 1rem; font-size: 0.82rem; }
.plain { color: var(--pico-muted-color); background: none; border-color: transparent; box-shadow: none; }
</style>
