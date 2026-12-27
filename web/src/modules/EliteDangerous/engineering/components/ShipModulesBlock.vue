<script setup lang="ts">
import { computed } from 'vue'
import type { FleetModule, FleetShip } from '@/modules/EliteDangerous/ship/types/ship.types'
import type { WishlistLine } from '../types/engineering.types'
import type { BuildSlot } from '../types/outfitting.types'
import { MODULE_GROUPS } from '../utils/engineeringLabels'
import { shipSlotRows } from '../utils/shipBuild'
import ModuleRow from './ModuleRow.vue'

// Équipement d'un vaisseau, une ligne par emplacement, par groupe du panneau du jeu ; une ligne améliorable s'ouvre au clic.
// slots : tous les emplacements du vaisseau, vide s'ils ne sont pas connus.
const props = defineProps<{ ship: FleetShip; slots: BuildSlot[]; wishlist: WishlistLine[]; canEdit: boolean }>()
const emit = defineEmits<{ select: [module: FleetModule] }>()

const groups = computed(() => MODULE_GROUPS
  .map(group => ({ ...group, rows: shipSlotRows(props.ship.modules ?? [], props.slots, group.category) }))
  .filter(group => group.rows.length > 0))

const wished = (module: FleetModule) => props.wishlist.some(line => line.slot === module.slot)
const clickable = (module: FleetModule) => props.canEdit && module.target !== null
const size = (module: FleetModule) => (module.class !== null && module.rating ? `${module.class}${module.rating}` : null)
</script>

<template>
  <section v-if="!ship.modules" class="card empty">
    <strong>Équipement inconnu</strong>
    <small>Pilote ce vaisseau une fois avec Tools lancé pour lire ses modules.</small>
  </section>

  <section v-else class="card module-groups">
    <div class="columns">
      <div v-for="group in groups" :key="group.category" class="group" :class="group.category">
        <h4><i class="mdi" :class="group.icon" aria-hidden="true" />{{ group.label }}</h4>
        <template v-for="{ slot, module } in group.rows" :key="slot">
          <ModuleRow
            v-if="module"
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
          <ModuleRow v-else :slot-name="slot" :name="null" :english-name="null" :size="null" :blueprint="null" :experimental="null" :grade="null" :quality="1" disabled />
        </template>
      </div>
    </div>
  </section>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

.dimmed:disabled { opacity: 0.5; }
</style>
