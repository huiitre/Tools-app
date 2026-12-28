<script setup lang="ts">
import { arrivalStarClass, isFirstDiscovery } from '@/modules/EliteDangerous/system/utils/currentSystem'
import { computed } from 'vue'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { useShipStore } from '@/modules/EliteDangerous/ship/store/ship.store'
import { useCommanderStore } from '@/modules/EliteDangerous/commander/store/commander.store'
import CommanderPanel from '@/modules/EliteDangerous/commander/components/CommanderPanel.vue'
import { useCurrentSystemStore } from '@/modules/EliteDangerous/system/store/currentSystem.store'
import { isOverlaySupported } from '@/modules/Core/Overlay/services/overlay.service'
import OnBoardBlock from '@/modules/EliteDangerous/ship/components/OnBoardBlock.vue'
import MissionsBlock from '@/modules/EliteDangerous/missions/components/MissionsBlock.vue'
import CollapsibleCard from '@/modules/EliteDangerous/shared/components/CollapsibleCard.vue'
import FuelGauge from './components/FuelGauge.vue'
import NextJumpBand from './components/NextJumpBand.vue'
import SamplingCompass from '@/modules/EliteDangerous/exobiology/components/SamplingCompass.vue'
import { useSamplingStore } from '@/modules/EliteDangerous/exobiology/store/sampling.store'
import { compassSeries } from '@/modules/EliteDangerous/exobiology/utils/sampling'
import { useUnsoldSamplesStore } from '@/modules/EliteDangerous/exobiology/store/unsold.store'
import { unsoldTotal } from '@/modules/EliteDangerous/exobiology/utils/unsoldSamples'
import { formatCredits } from '@/modules/EliteDangerous/shared/utils/formatCredits'
import { useExplorationStore } from '@/modules/EliteDangerous/exploration/store/exploration.store'
import ArrivalStar from './components/ArrivalStar.vue'
import StarGlyph from './components/StarGlyph.vue'
import SystemBodiesTable from './components/SystemBodiesTable.vue'
import { useBodyFilterStore } from '@/modules/EliteDangerous/system/store/bodyFilter.store'
import { systemExobiology } from '@/modules/EliteDangerous/exobiology/utils/bodyExobiology'
import { currentSystemOverlayShown, startCurrentSystemOverlay, toggleCurrentSystemOverlay } from './overlay/currentSystemOverlay.bridge'

const navigation = useNavigationStore()
const ship = useShipStore()
const commander = useCommanderStore()
const current = useCurrentSystemStore()
const sampling = useSamplingStore()
const unsold = useUnsoldSamplesStore()
const exploration = useExplorationStore()
// Ce qui attend d'être vendu en station, sur tout l'historique.
const toSell = computed(() => [
  { label: 'Prélèvements à vendre', icon: 'mdi-dna', count: `${unsold.samples.length} analyse${unsold.samples.length > 1 ? 's' : ''}`, total: unsoldTotal(unsold.samples) },
  { label: 'Découvertes à vendre', icon: 'mdi-telescope', count: `${exploration.unsold.systems} système${exploration.unsold.systems > 1 ? 's' : ''}`, total: exploration.unsold.total },
])
const overlaySupported = isOverlaySupported()
startCurrentSystemOverlay()

const system = computed(() => current.system)
const compass = computed(() => compassSeries(sampling.series, navigation.nearbyBody?.bodyId ?? null, current.system?.id64 ?? null))
const bodies = computed(() => system.value?.bodies ?? [])
const bodyFilter = useBodyFilterStore()
const exobiology = computed(() => systemExobiology(system.value, bodyFilter.excludedSpecies))
const allExobiology = computed(() => systemExobiology(system.value))
const starClass = computed(() => arrivalStarClass(system.value) ?? bodies.value.find(body => body.kind === 'star' && body.type)?.type ?? null)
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
    <aside class="side-column">
      <div class="to-sell">
        <section v-for="item in toSell" :key="item.label" class="card">
          <span class="stat-label"><i :class="['mdi', item.icon]" aria-hidden="true" /> {{ item.label }}</span>
          <span class="value"><strong class="amount">{{ formatCredits(item.total) }}</strong><span class="count">{{ item.count }}</span></span>
        </section>
      </div>
      <section v-if="commander.commander" class="card">
        <CommanderPanel :commander="commander.commander" :ship="ship.info" />
      </section>
    </aside>

    <div class="main-column">
      <section class="hero card">
        <StarGlyph v-if="starClass" :star-class="starClass" :size="56" />
        <span v-else class="no-star"><i class="mdi mdi-help" aria-hidden="true" /></span>
        <div class="identity">
          <h2>
            <i v-if="isFirstDiscovery(system)" class="mdi mdi-star-four-points first-system" title="Première découverte : un astre n'avait jamais été découvert" />
            {{ system?.name ?? 'Système inconnu' }}
          </h2>
          <small>
            <template v-if="starClass"><ArrivalStar :star-class="starClass" detailed /> · </template>{{ scanState }}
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

      <section v-if="compass" class="card">
        <SamplingCompass :series="compass" :position="sampling.position" />
      </section>

      <section v-if="navigation.nextJump" class="card band">
        <NextJumpBand :next-jump="navigation.nextJump" :jumping="navigation.jumpStartedAt !== null" />
      </section>

      <MissionsBlock />

      <CollapsibleCard title="Astres du système" storage-key="elite.dashboard.bodies" open-by-default>
        <SystemBodiesTable v-if="bodies.length" :bodies="bodies" :exobiology="exobiology" :all-exobiology="allExobiology" :nearby-body-id="navigation.nearbyBody?.bodyId ?? null" />
        <div v-else class="empty">
          <i class="mdi mdi-radar" aria-hidden="true" />
          <strong>Aucun astre connu</strong>
          <small>Fais un scan de découverte (klaxon) ou scanne les astres.</small>
        </div>
      </CollapsibleCard>

      <OnBoardBlock />
    </div>
  </div>
</template>

<style lang="scss" scoped>
.current-system-page {
  display: grid;
  // Ventes et commandant en colonne à gauche : le reste de la page commence en haut.
  grid-template-columns: 15rem minmax(0, 1fr);
  align-items: start;
  gap: 0.75rem;
}

.side-column, .main-column {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
  min-width: 0;
}

// Reste visible quand la liste des astres défile.
.side-column {
  position: sticky;
  top: 1rem;
}

// Écran étroit : la colonne repasse au-dessus.
@media (max-width: 900px) {
  .current-system-page { grid-template-columns: minmax(0, 1fr); }
  .side-column { position: static; }
}

.card {
  padding: 1rem 1.1rem;
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-card-border-color);
  border-radius: var(--pico-border-radius);
}

.to-sell {
  display: flex;
  flex-wrap: wrap;
  gap: 0.75rem;

  .card {
    display: flex;
    flex-direction: column;
    gap: 0.15rem;
    flex: 1 1 13rem;
    padding: 0.6rem 1.1rem;
  }

  .value {
    display: flex;
    align-items: baseline;
    gap: 0.5rem;
  }

  .amount { color: #f5c542; font-size: 1.15rem; }
  .count { color: var(--pico-muted-color); font-size: 0.8rem; }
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

  .first-system { color: #f5c542; }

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
