<script setup lang="ts">
import { computed, watch } from 'vue'
import { useEngineeringStore } from '@/modules/EliteDangerous/engineering/store/engineering.store'
import { useStoredItemsStore } from '@/modules/EliteDangerous/engineering/store/storedItems.store'
import { useFrenchNamesStore } from '@/modules/EliteDangerous/frenchNames/store/frenchNames.store'
import { useShipStore } from '../store/ship.store'
import { cargoGroup, materialGroups } from '../utils/onBoard'

// Tout ce que le commandant a sur lui, en direct : soute et drones, puis matériaux par type.
const engineering = useEngineeringStore()
const ship = useShipStore()
const catalogue = useStoredItemsStore()

// Relu quand la base a appris des noms français.
watch(() => useFrenchNamesStore().learned, () => void catalogue.load(), { immediate: true })

// Noms pas encore reçus : rien, plutôt que des symboles.
const named = computed(() => catalogue.items.size > 0)
const hold = computed(() => named.value && ship.cargo ? cargoGroup(ship.cargo.items, catalogue.items) : null)
const materials = computed(() => named.value && engineering.materials ? materialGroups(engineering.materials.items, catalogue.items) : [])
</script>

<template>
  <section v-if="hold || materials.length > 0" class="card">
    <h4>À bord</h4>
    <div v-if="hold" class="hold">
      <strong><i class="mdi" :class="hold.icon" aria-hidden="true" /> {{ hold.label }}</strong>
      <strong>{{ hold.total }}<template v-if="ship.cargoCapacity !== null"> / {{ ship.cargoCapacity }}</template> t</strong>
      <span v-for="line in hold.lines" :key="line.symbol">{{ line.name }} <strong>{{ line.count }}</strong></span>
    </div>
    <div v-if="materials.length > 0" class="groups">
      <table v-for="group in materials" :key="group.label">
        <colgroup><col class="grade-column"><col><col class="count-column"></colgroup>
        <thead>
          <tr>
            <th scope="col" colspan="2"><i class="mdi" :class="group.icon" aria-hidden="true" /> {{ group.label }}</th>
            <th scope="col" class="count">{{ group.total }}</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="line in group.lines" :key="line.symbol">
            <td><span v-if="line.grade" class="grade" :class="`g${line.grade}`">G{{ line.grade }}</span></td>
            <td>{{ line.name }}</td>
            <td class="count">{{ line.count }}</td>
          </tr>
        </tbody>
      </table>
    </div>
  </section>
</template>

<style lang="scss" scoped>
@use '@/modules/EliteDangerous/engineering/components/engineering.scss';

// Même carte que les autres blocs du tableau de bord.
.card {
  padding: 1rem 1.1rem;

  h4 { margin: 0 0 0.75rem; font-size: 0.95rem; }
}

.hold {
  display: flex;
  flex-wrap: wrap;
  gap: 0.25rem 1.25rem;
  margin-bottom: 1rem;
  font-size: 0.85rem;
  font-variant-numeric: tabular-nums;

  .mdi { color: var(--pico-primary); }
}

.groups {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(13rem, 1fr));
  align-items: start;
  gap: 1.25rem 2rem;
}

table {
  width: 100%;
  margin: 0;
  font-size: 0.82rem;
  table-layout: fixed;

  th, td { padding: 0.25rem 0; background: none; border-bottom: 1px solid var(--pico-muted-border-color); }
  th { font-size: 0.85rem; font-weight: 600; }
  th:first-child { text-align: left; }
  th .mdi { color: var(--pico-primary); }
  tbody tr:last-child td { border-bottom: none; }
}

.grade-column { width: 2rem; }
.count-column { width: 3.5rem; }
.count { text-align: right; white-space: nowrap; font-variant-numeric: tabular-nums; }
td.count { font-weight: 600; }
</style>
