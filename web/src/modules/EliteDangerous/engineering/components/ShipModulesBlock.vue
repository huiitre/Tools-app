<script setup lang="ts">
import { computed } from 'vue'
import type { FleetModule, FleetShip } from '@/modules/EliteDangerous/ship/types/ship.types'
import { EQUIPMENT_GROUPS } from '../utils/engineeringLabels'
import ModuleRow from './ModuleRow.vue'

// Équipement d'un vaisseau possédé tel que le journal le donne, quand sa fiche n'est pas disponible : à lire seulement.
const props = defineProps<{ ship: FleetShip }>()

const groups = computed(() => EQUIPMENT_GROUPS
  .map(group => ({ ...group, modules: (props.ship.modules ?? []).filter(module => module.category === group.category) }))
  .filter(group => group.modules.length > 0))

const size = (module: FleetModule) => (module.class !== null && module.rating ? `${module.class}${module.rating}` : null)
</script>

<template>
  <section v-if="!ship.modules" class="card empty">
    <strong>Équipement inconnu</strong>
    <small>Pilote ce vaisseau une fois avec Tools lancé pour lire ses modules.</small>
  </section>

  <section v-else class="card module-groups">
    <p class="muted">Caractéristiques de ce vaisseau indisponibles : ses modules ne se modifient pas.</p>
    <div class="columns">
      <div v-for="group in groups" :key="group.category" class="group" :class="group.category">
        <h4><i class="mdi" :class="group.icon" aria-hidden="true" />{{ group.label }}</h4>
        <ModuleRow
          v-for="module in group.modules"
          :key="module.slot"
          :slot-name="module.slot"
          :name="module.nameFr ?? module.name ?? module.item"
          :english-name="module.name ?? module.item"
          :size="size(module)"
          :target="module.target"
          :blueprint="module.blueprint ?? module.engineering?.blueprintName ?? null"
          :experimental="module.experimental ?? module.engineering?.experimentalEffect ?? null"
          :grade="module.engineering?.level ?? null"
          :quality="module.engineering?.quality ?? 1"
          disabled
        />
      </div>
    </div>
  </section>
</template>

<style lang="scss" scoped>
@use './engineering.scss';
</style>
