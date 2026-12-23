<script setup lang="ts">
import { computed } from 'vue'
import type { FleetModule, FleetShip, WishlistLine } from '../types/engineering.types'
import { MODULE_GROUPS, slotLabel } from '../utils/engineeringLabels'
import GradePips from './GradePips.vue'

// Équipement d'un vaisseau en tuiles, par groupe du panneau du jeu ; une tuile améliorable s'ouvre au clic.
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
  <div class="modules-block">
    <section v-if="!ship.modules" class="card empty-ship">
      <i class="mdi mdi-help-circle-outline" aria-hidden="true" />
      <strong>Équipement inconnu</strong>
      <small>Pilote ce vaisseau une fois avec Tools lancé pour lire ses modules.</small>
    </section>

    <section v-for="group in groups" :key="group.category" class="card group">
      <h4>{{ group.label }} <small>{{ group.modules.length }}</small></h4>
      <div class="tiles">
        <button
          v-for="module in group.modules"
          :key="module.slot"
          type="button"
          class="tile"
          :class="{ engineered: module.engineering, locked: !module.target }"
          :disabled="!clickable(module)"
          :title="module.target ? `Planifier : ${module.target}` : 'Aucun plan d\'ingénieur pour ce module'"
          @click="emit('select', module)"
        >
          <span class="top">
            <span class="slot">{{ slotLabel(module.slot) }}</span>
            <span v-if="wished(module)" class="wished" title="Dans la wishlist"><i class="mdi mdi-star" aria-hidden="true" />{{ wished(module) }}</span>
          </span>
          <span class="name">
            <span v-if="size(module)" class="size">{{ size(module) }}</span>
            {{ module.name ?? module.item }}
          </span>
          <span v-if="module.engineering" class="engineering">
            <span class="blueprint">{{ module.blueprint ?? module.engineering.blueprintName }}</span>
            <GradePips :level="module.engineering.level" :quality="module.engineering.quality" />
          </span>
          <span v-else-if="module.target" class="engineering idle"><i class="mdi mdi-plus-circle-outline" aria-hidden="true" /> Planifier</span>
          <span v-else class="engineering idle">Sans plan</span>
          <span v-if="module.experimental ?? module.engineering?.experimentalEffect" class="experimental">
            <i class="mdi mdi-flask-outline" aria-hidden="true" /> {{ module.experimental ?? module.engineering?.experimentalEffect }}
          </span>
        </button>
      </div>
    </section>
  </div>
</template>

<style lang="scss" scoped>
.modules-block { display: flex; flex-direction: column; gap: 0.75rem; min-width: 0; }

.group h4 small { margin-left: 0.3rem; color: var(--pico-muted-color); font-size: 0.75rem; font-weight: 500; }

.tiles {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(14.5rem, 1fr));
  gap: 0.5rem;
}

.tile {
  position: relative;
  display: flex;
  flex-direction: column;
  gap: 0.3rem;
  width: auto;
  min-width: 0;
  margin: 0;
  padding: 0.6rem 0.7rem 0.65rem;
  color: var(--pico-color);
  font-size: 0.82rem;
  font-weight: 400;
  text-align: left;
  background: color-mix(in srgb, var(--pico-card-background-color) 70%, var(--pico-background-color));
  border: 1px solid var(--pico-muted-border-color);
  border-left: 3px solid var(--pico-muted-border-color);
  border-radius: calc(var(--pico-border-radius) * 1.5);
  box-shadow: none;
  transition: border-color 0.15s, transform 0.15s, background 0.15s;

  &.engineered { border-left-color: var(--pico-primary); }

  &:not(:disabled):hover,
  &:not(:disabled):focus-visible {
    border-color: var(--pico-primary);
    background: color-mix(in srgb, var(--pico-primary) 7%, var(--pico-card-background-color));
    transform: translateY(-1px);
    cursor: pointer;
  }

  &:disabled { opacity: 1; cursor: default; }
  &.locked { opacity: 0.55; }
}

.top { display: flex; justify-content: space-between; align-items: center; gap: 0.5rem; }

.slot {
  color: var(--pico-muted-color);
  font-size: 0.66rem;
  font-weight: 600;
  letter-spacing: 0.04em;
  text-transform: uppercase;
}

.wished { color: #f5a623; font-size: 0.75rem; font-weight: 700; }

.name {
  overflow: hidden;
  font-weight: 600;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.size {
  margin-right: 0.2rem;
  padding: 0 0.3rem;
  color: var(--pico-muted-color);
  font-size: 0.7rem;
  font-weight: 700;
  border: 1px solid var(--pico-muted-border-color);
  border-radius: 4px;
}

.engineering {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.5rem;
  font-size: 0.75rem;

  &.idle { justify-content: flex-start; gap: 0.25rem; color: var(--pico-muted-color); }
}

.blueprint { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
.experimental { color: #e86bd8; font-size: 0.72rem; }

.empty-ship {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 0.2rem;
  color: var(--pico-muted-color);
  text-align: center;

  .mdi { font-size: 1.8rem; }
  strong { color: var(--pico-color); }
}
</style>
