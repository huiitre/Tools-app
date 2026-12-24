<script setup lang="ts">
import { computed } from 'vue'
import type { FleetModule, FleetShip, WishlistLine } from '../types/engineering.types'
import { MODULE_GROUPS, slotLabel } from '../utils/engineeringLabels'
import GradeLevel from './GradeLevel.vue'

// Équipement d'un vaisseau, une ligne par module, par groupe du panneau du jeu ; une ligne améliorable s'ouvre au clic.
const props = defineProps<{ ship: FleetShip; wishlist: WishlistLine[]; canEdit: boolean }>()
const emit = defineEmits<{ select: [module: FleetModule] }>()

const groups = computed(() => MODULE_GROUPS
  .map(group => ({ ...group, modules: (props.ship.modules ?? []).filter(module => module.category === group.category) }))
  .filter(group => group.modules.length > 0))

const wished = (module: FleetModule) => props.wishlist.filter(line => line.slot === module.slot).length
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
      <button
        v-for="module in group.modules"
        :key="module.slot"
        type="button"
        class="module"
        :disabled="!clickable(module)"
        :title="module.target ? `Planifier : ${module.target}` : 'Aucun plan d\'ingénieur pour ce module'"
        @click="emit('select', module)"
      >
        <span class="slot">{{ slotLabel(module.slot) }}</span>
        <span class="name" :title="module.name ?? module.item">{{ module.nameFr ?? module.name ?? module.item }} <small v-if="size(module)">{{ size(module) }}</small></span>
        <span class="engineering">
          <template v-if="module.engineering">
            {{ module.blueprint ?? module.engineering.blueprintName }}
            <small v-if="module.experimental ?? module.engineering.experimentalEffect" class="experimental">+ {{ module.experimental ?? module.engineering.experimentalEffect }}</small>
          </template>
        </span>
        <GradeLevel v-if="module.engineering" :level="module.engineering.level" :quality="module.engineering.quality" />
        <span v-else />
        <i v-if="wished(module)" class="mdi mdi-star wished" title="Dans la wishlist" />
      </button>
    </div>
  </section>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

.group + .group { margin-top: 1rem; }

.module {
  display: grid;
  grid-template-columns: 9rem minmax(0, 1.1fr) minmax(0, 1.2fr) 4rem 1rem;
  align-items: baseline;
  gap: 0.75rem;
  width: 100%;
  margin: 0;
  padding: 0.35rem 0.4rem;
  color: var(--pico-color);
  font-size: 0.82rem;
  font-weight: 400;
  text-align: left;
  background: none;
  border: none;
  border-top: 1px solid var(--pico-muted-border-color);
  border-radius: 0;
  box-shadow: none;

  &:not(:disabled):hover,
  &:not(:disabled):focus-visible { background: color-mix(in srgb, var(--pico-muted-color) 12%, transparent); }

  &:disabled { opacity: 0.5; cursor: default; }

  @media (max-width: 760px) {
    grid-template-columns: minmax(0, 1fr) auto 1rem;
    row-gap: 0;

    .slot { grid-column: 1 / -1; }
    .engineering { grid-row: 3; grid-column: 1 / -1; }
    .engineering:empty { display: none; }
  }
}

.slot { color: var(--pico-muted-color); font-size: 0.75rem; }
.name, .engineering { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
small:not(.experimental) { color: var(--pico-muted-color); font-size: 0.75rem; }
.experimental { font-size: 0.75rem; }
.wished { color: #f5a623; font-size: 0.85rem; }
</style>
