<script setup lang="ts">
import { storeToRefs } from 'pinia'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { useBodySearchStore } from '../store/bodySearch.store'
import { ATMOSPHERES, SUBTYPES, VOLCANISM_TYPES, atmosphereLabel, subtypeLabel, volcanismLabel } from '../utils/bodyChoices'
import ChoicePicker from './ChoicePicker.vue'
import RangeField from './RangeField.vue'
import SystemNameField from './SystemNameField.vue'

const emit = defineEmits<{ search: [] }>()
const store = useBodySearchStore()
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
      <label title="Écarte les astres revus depuis Odyssey, le 19 mai 2021 : quelqu'un y est peut-être déjà passé">
        Pas mise à jour depuis le
        <input v-model="criteria.updatedBefore" type="date" min="2014-01-01">
      </label>
    </div>

    <div class="pickers">
      <ChoicePicker v-model="criteria.subtypes" label="Type" :choices="SUBTYPES" :label-of="subtypeLabel" empty="Tous les types" />
      <ChoicePicker v-model="criteria.atmospheres" label="Atmosphère" :choices="ATMOSPHERES" :label-of="atmosphereLabel" empty="Toutes les atmosphères" />
    </div>

    <div class="fields">
      <RangeField v-model="criteria.temperature" label="Température" unit="K" />
      <RangeField v-model="criteria.gravity" label="Gravité" unit="g" />
      <RangeField v-model="criteria.distanceToArrival" label="Distance à l'étoile" unit="ls" />
    </div>

    <details>
      <summary>Plus de critères</summary>
      <div class="fields">
        <RangeField v-model="criteria.pressure" label="Pression" unit="atm" />
        <label>
          Signaux biologiques <small>(minimum)</small>
          <input v-model.number="criteria.minBiologicalSignals" type="number" min="0" step="1">
        </label>
        <label>
          Valeur cartographiée <small>(minimum, cr)</small>
          <input v-model.number="criteria.minMappingValue" type="number" min="0" step="1">
        </label>
      </div>
      <ChoicePicker v-model="criteria.volcanismTypes" label="Volcanisme" :choices="VOLCANISM_TYPES" :label-of="volcanismLabel" empty="Tous" />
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
