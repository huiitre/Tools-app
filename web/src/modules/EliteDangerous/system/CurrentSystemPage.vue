<script setup lang="ts">
import { computed } from 'vue'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { useShipStore } from '@/modules/EliteDangerous/ship/store/ship.store'
import { useCurrentSystemStore } from '@/modules/EliteDangerous/system/store/currentSystem.store'
import { isOverlaySupported } from '@/modules/Core/Overlay/services/overlay.service'
import FuelGauge from './components/FuelGauge.vue'
import NextJumpBand from './components/NextJumpBand.vue'
import StarGlyph from './components/StarGlyph.vue'
import SystemBodiesTable from './components/SystemBodiesTable.vue'
import { starLabel } from './bodyLabels'
import { useBodyFilterStore } from '@/modules/EliteDangerous/system/store/bodyFilter.store'
import { systemExobiology } from '@/modules/EliteDangerous/exobiology/utils/bodyExobiology'
import { currentSystemOverlayShown, startCurrentSystemOverlay, toggleCurrentSystemOverlay } from './overlay/currentSystemOverlay.bridge'

const navigation = useNavigationStore()
const ship = useShipStore()
const current = useCurrentSystemStore()
const overlaySupported = isOverlaySupported()
startCurrentSystemOverlay()

const system = computed(() => current.system)
const bodies = computed(() => system.value?.bodies ?? [])
const bodyFilter = useBodyFilterStore()
const exobiology = computed(() => systemExobiology(system.value, bodyFilter.excludedSpecies))
const mainStar = computed(() => bodies.value.find(body => body.kind === 'star' && body.type) ?? null)
const knownBodies = computed(() => bodies.value.filter(body => body.kind).length)
const scanState = computed(() => {
  if (!system.value) return 'Lance le jeu ou fais un saut.'
  if (system.value.allBodiesFound) return 'Tous les astres trouvés'
  if (system.value.bodyCount === null) return 'Scan de découverte à faire'
  return 'Astres restant à trouver'
})

const stats = computed(() => [
  { label: 'Astres', value: system.value?.bodyCount ? `${knownBodies.value} / ${system.value.bodyCount}` : String(knownBodies.value), icon: 'mdi-orbit' },
  { label: 'Biologie', value: String(bodies.value.filter(body => body.biologicalSignals > 0).length), icon: 'mdi-leaf' },
  { label: 'Géologie', value: String(bodies.value.filter(body => body.geologicalSignals > 0).length), icon: 'mdi-volcano' },
  { label: 'Atterrissables', value: String(bodies.value.filter(body => body.landable).length), icon: 'mdi-rv-truck' },
])
</script>

<template>
  <div class="current-system-page">
    <section class="hero card">
      <StarGlyph v-if="mainStar?.type" :star-class="mainStar.type" :size="56" />
      <span v-else class="no-star"><i class="mdi mdi-help" aria-hidden="true" /></span>
      <div class="identity">
        <h2>{{ system?.name ?? 'Système inconnu' }}</h2>
        <small>
          <template v-if="mainStar?.type">{{ starLabel(mainStar.type) }} · </template>{{ scanState }}
        </small>
      </div>
      <ul class="stats">
        <li v-for="stat in stats" :key="stat.label">
          <span class="stat-label"><i :class="['mdi', stat.icon]" aria-hidden="true" /> {{ stat.label }}</span>
          <strong>{{ stat.value }}</strong>
        </li>
        <li>
          <span class="stat-label">Carburant</span>
          <FuelGauge v-if="ship.fuel" :fuel="ship.fuel" class="fuel" />
          <strong v-else>—</strong>
        </li>
      </ul>
      <button
        v-if="overlaySupported"
        type="button"
        class="overlay-button"
        :class="{ outline: !currentSystemOverlayShown }"
        @click="toggleCurrentSystemOverlay"
      >
        <i class="mdi mdi-picture-in-picture-top-right" aria-hidden="true" />
        {{ currentSystemOverlayShown ? "Fermer l'overlay" : 'Overlay' }}
      </button>
    </section>

    <section v-if="navigation.nextJump" class="card band">
      <NextJumpBand :next-jump="navigation.nextJump" :jumping="navigation.jumpStartedAt !== null" />
    </section>

    <section class="card">
      <h4>Astres du système</h4>
      <SystemBodiesTable v-if="bodies.length" :bodies="bodies" :exobiology="exobiology" />
      <div v-else class="empty">
        <i class="mdi mdi-radar" aria-hidden="true" />
        <strong>Aucun astre connu</strong>
        <small>Fais un scan de découverte (klaxon) ou scanne les astres.</small>
      </div>
    </section>
  </div>
</template>

<style lang="scss" scoped>
.current-system-page {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
  width: 100%;
  max-width: 1300px;
  margin: 0 auto;
  padding: 1rem 1.5rem;
}

.card {
  padding: 1rem 1.1rem;
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-card-border-color);
  border-radius: var(--pico-border-radius);

  h4 { margin: 0 0 0.75rem; font-size: 0.95rem; }
}

.hero {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 1.25rem;
}

.no-star {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 56px;
  height: 56px;
  border: 1px dashed var(--pico-muted-border-color);
  border-radius: 50%;
  color: var(--pico-muted-color);
  font-size: 1.4rem;
}

.identity {
  display: flex;
  flex-direction: column;
  min-width: 14rem;

  h2 {
    margin: 0;
    font-size: 1.3rem;
  }

  small {
    color: var(--pico-muted-color);
    font-size: 0.8rem;
  }
}

.stats {
  display: flex;
  flex: 1;
  flex-wrap: wrap;
  justify-content: flex-end;
  gap: 1.5rem;
  margin: 0;
  padding: 0;
  list-style: none;

  li {
    display: flex;
    flex-direction: column;
    margin: 0;
    list-style: none;
  }

  strong { font-size: 1.2rem; font-variant-numeric: tabular-nums; }
}

.stat-label {
  color: var(--pico-muted-color);
  font-size: 0.75rem;
  white-space: nowrap;
}

.fuel { margin-top: 0.35rem; font-size: 0.95rem; }

.overlay-button {
  margin: 0;
  width: auto;
  padding: 0.3rem 0.75rem;
  font-size: 0.8rem;
}

.band { padding: 0.55rem 1.1rem; }

.empty {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 0.2rem;
  padding: 1.5rem 0;
  color: var(--pico-muted-color);
  text-align: center;

  .mdi { font-size: 1.8rem; }
  strong { color: var(--pico-color); font-size: 0.9rem; }
  small { font-size: 0.78rem; }
}
</style>
