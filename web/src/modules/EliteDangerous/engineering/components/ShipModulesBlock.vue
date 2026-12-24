<script setup lang="ts">
import { computed } from 'vue'
import type { FleetModule, FleetShip, WishlistLine } from '../types/engineering.types'
import { MODULE_GROUPS } from '../utils/engineeringLabels'
import ModuleRow from './ModuleRow.vue'

// Équipement d'un vaisseau, une ligne par module, par groupe du panneau du jeu ; une ligne améliorable s'ouvre au clic.
const props = defineProps<{ ship: FleetShip; wishlist: WishlistLine[]; canEdit: boolean }>()
const emit = defineEmits<{ select: [module: FleetModule] }>()

const groups = computed(() => MODULE_GROUPS
  .map(group => ({ ...group, modules: (props.ship.modules ?? []).filter(module => module.category === group.category) }))
  .filter(group => group.modules.length > 0))

const wished = (module: FleetModule) => props.wishlist.some(line => line.slot === module.slot)
const clickable = (module: FleetModule) => props.canEdit && module.target !== null
const size = (module: FleetModule) => (module.class !== null && module.rating ? `${module.class}${module.rating}` : null)
</script>

<template>
  <section v-if="!ship.modules" class="card empty">
    <strong>Équipement inconnu</strong>
    <small>Pilote ce vaisseau une fois avec Tools lancé pour lire ses modules.</small>
  </section>

  <section v-else class="card">
    <div v-for="group in groups" :key="group.category" class="group">
      <h4><i class="mdi" :class="group.icon" aria-hidden="true" />{{ group.label }}</h4>
      <ModuleRow
        v-for="module in group.modules"
        :key="module.slot"
        :slot-name="module.slot"
        :name="module.nameFr ?? module.name ?? module.item"
        :english-name="module.name ?? module.item"
        :size="size(module)"
        :blueprint="module.blueprint ?? module.engineering?.blueprintName ?? null"
        :experimental="module.experimental ?? module.engineering?.experimentalEffect ?? null"
        :grade="module.engineering?.level ?? null"
        :quality="module.engineering?.quality ?? 1"
        :wished="wished(module)"
        :class="{ dimmed: !clickable(module) }"
        :disabled="!clickable(module)"
        :title="module.target ? `Planifier : ${module.target}` : 'Aucun plan d\'ingénieur pour ce module'"
        @click="emit('select', module)"
      />
    </div>
  </section>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

.group + .group { margin-top: 1rem; }

.dimmed:disabled { opacity: 0.5; }
</style>
