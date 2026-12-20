<script setup lang="ts">
import { knownFromTitle } from '@/modules/EliteDangerous/system/utils/knownBodies'
import { computed, ref } from 'vue'
import type { BodyCategory, SystemBody } from '@/modules/EliteDangerous/system/types/system.types'
import type { BodyExobiology } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'
import ExobioLines from '@/modules/EliteDangerous/exobiology/components/ExobioLines.vue'
import SpeciesFilterModal from '@/modules/EliteDangerous/exobiology/components/SpeciesFilterModal.vue'
import { useBodyFilterStore } from '@/modules/EliteDangerous/system/store/bodyFilter.store'
import { bodyTypeLabel, formatLs, starLabel } from '../bodyLabels'
import { groupBodies } from '../utils/bodyGroups'
import { bodyMatches } from '../utils/bodyFilter'
import { bodyValueAfterMapping, firstMappingPossible } from '../utils/bodyValue'
import { formatCredits } from '@/modules/EliteDangerous/exobiology/utils/formatCredits'
import PlanetGlyph from './PlanetGlyph.vue'
import StarGlyph from './StarGlyph.vue'

// Astres du système pour la page : groupés par étoile, filtrés par catégorie (filtre repris par l'overlay).
const props = defineProps<{
  bodies: SystemBody[]
  // Par identifiant d'astre ; absent = pas de biologie.
  exobiology: Record<number, BodyExobiology>
  // Même chose sans les espèces décochées, pour l'aperçu des éléments masqués.
  allExobiology: Record<number, BodyExobiology>
  // Astre dont le commandant est proche (croisière orbitale, surface) ; null sinon.
  nearbyBodyId: number | null
}>()

const filter = useBodyFilterStore()
const speciesOpen = ref(false)
// Aperçu de tout ce que les filtres cachent, estompé ; les filtres ne changent pas.
const showHidden = ref(false)

const shownExobiology = computed(() => showHidden.value ? props.allExobiology : props.exobiology)

const categories: { key: BodyCategory; label: string; icon: string }[] = [
  { key: 'bio', label: 'Biologie', icon: 'mdi-leaf' },
  { key: 'geo', label: 'Géologie', icon: 'mdi-volcano' },
  { key: 'terraformable', label: 'Terraformables', icon: 'mdi-earth-plus' },
  { key: 'notable', label: 'Mondes notables', icon: 'mdi-earth' },
]

const groups = computed(() => groupBodies(props.bodies)
  .map(group => ({
    ...group,
    bodies: group.bodies
      .map(item => ({ ...item, hidden: !bodyMatches(item.body, props.exobiology[item.body.bodyId], filter.categories) }))
      .filter(item => showHidden.value || !item.hidden),
  }))
  .filter(group => showHidden.value || filter.categories.length === 0 || group.bodies.length > 0))

const shownCount = computed(() => groups.value.reduce((sum, group) => sum + group.bodies.filter(item => !item.hidden).length, 0))

function applySpecies(excluded: string[]) {
  filter.setExcludedSpecies(excluded)
  speciesOpen.value = false
}
</script>

<template>
  <div class="bodies-table">
    <div class="filters">
      <div class="categories">
        <button
          v-for="category in categories"
          :key="category.key"
          type="button"
          :class="{ active: filter.categories.includes(category.key) }"
          :aria-pressed="filter.categories.includes(category.key)"
          @click="filter.toggleCategory(category.key)"
        >
          <i :class="['mdi', category.icon]" aria-hidden="true" /> {{ category.label }}
        </button>
      </div>
      <button type="button" class="plants" @click="speciesOpen = true">
        <i class="mdi mdi-sprout" aria-hidden="true" /> Plantes
        <span v-if="filter.excludedSpecies.length" class="count">{{ filter.excludedSpecies.length }} masquée{{ filter.excludedSpecies.length > 1 ? 's' : '' }}</span>
      </button>
      <label class="preview">
        <input v-model="showHidden" type="checkbox" /> Afficher les éléments masqués
      </label>
      <span class="shown">
        {{ filter.categories.length ? `${shownCount} / ${bodies.length} astres` : 'Tous les astres' }}
      </span>
    </div>

    <p v-if="groups.length === 0" class="empty">Aucun astre ne correspond.</p>

    <section v-for="group in groups" :key="group.key" class="group">
      <header class="group-header">
        <StarGlyph v-if="group.star?.type" :star-class="group.star.type" :size="22" />
        <span v-else class="barycentre"><i class="mdi mdi-orbit" aria-hidden="true" /></span>
        <strong>{{ !group.star ? `Étoiles ${group.key.split('').join(' et ')}` : group.key ? `Étoile ${group.key}` : 'Étoile principale' }}</strong>
        <span class="muted">{{ group.star?.type ? starLabel(group.star.type) : 'Orbite autour des deux étoiles' }}</span>
        <span v-if="group.star" class="distance">{{ formatLs(group.star.distanceLs) }}</span>
      </header>

      <div
        v-for="{ body, depth, hidden } in group.bodies"
        :key="body.bodyId"
        class="row"
        :class="{ unscanned: !body.kind, 'has-bio': shownExobiology[body.bodyId], 'filtered-out': hidden }"
      >
        <span class="name" :style="{ paddingLeft: `${depth * 1.1}rem` }">
          <i v-if="depth > 0" class="mdi mdi-subdirectory-arrow-right moon" aria-hidden="true" />
          <PlanetGlyph :planet-class="body.type" :size="depth > 0 ? 12 : 16" />
          {{ body.shortName }}
          <i v-if="body.bodyId === nearbyBodyId" class="mdi mdi-account here" title="Tu es ici" aria-label="Tu es ici" />
          <i v-if="body.knownFrom" class="mdi mdi-cloud-outline known" :title="knownFromTitle(body.knownFrom)" :aria-label="knownFromTitle(body.knownFrom)" />
        </span>
        <span class="type">{{ body.kind ? bodyTypeLabel(body) : 'Non scanné' }}</span>
        <span class="signals">
          <span v-if="body.landable" :class="['chip', 'foot', { untouched: body.details?.wasFootfalled === false }]" :title="body.details?.wasFootfalled === false ? 'Atterrissable, personne n\'y a encore débarqué' : 'Atterrissable'" :aria-label="body.details?.wasFootfalled === false ? 'Atterrissable, personne n\'y a encore débarqué' : 'Atterrissable'"><i class="mdi mdi-shoe-print" /></span>
          <span v-if="body.biologicalSignals" class="chip bio">
            <i class="mdi mdi-leaf" aria-hidden="true" /> {{ body.biologicalSignals }}
            <template v-if="body.genera.length"> · {{ body.genera.map(genus => genus.label).join(', ') }}</template>
          </span>
          <span v-if="body.geologicalSignals" class="chip geo"><i class="mdi mdi-volcano" aria-hidden="true" /> {{ body.geologicalSignals }}</span>
          <span v-if="body.terraformable" class="chip terra">Terraformable</span>
          <span v-if="body.wasDiscovered === false" class="chip first">Jamais découvert</span>
          <span v-if="firstMappingPossible(body)" class="chip first-map" title="Personne ne l'a cartographiée : bonus du premier DSS">DSS</span>
        </span>
        <span class="value" :title="body.kind === 'planet' ? 'Valeur après DSS' : 'Valeur du scan'">{{ bodyValueAfterMapping(body) === null ? '' : formatCredits(bodyValueAfterMapping(body)!) }}</span>
        <span class="distance">{{ formatLs(body.distanceLs) }}</span>
        <ExobioLines
          v-if="shownExobiology[body.bodyId]"
          class="exobio-lines"
          :style="{ marginLeft: `${depth * 1.1 + 1.6}rem` }"
          :exobiology="shownExobiology[body.bodyId]"
          :hidden-species="showHidden ? filter.excludedSpecies : []"
        />
      </div>
    </section>

    <SpeciesFilterModal :open="speciesOpen" :excluded="filter.excludedSpecies" @apply="applySpecies" @close="speciesOpen = false" />
  </div>
</template>

<style lang="scss" scoped>
.bodies-table {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
}

.filters {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.6rem;

  button {
    margin: 0;
    width: auto;
    padding: 0.25rem 0.7rem;
    background: transparent;
    color: var(--pico-muted-color);
    font-size: 0.78rem;

    &:hover { color: inherit; }
  }
}

.categories {
  display: inline-flex;
  padding: 2px;
  border: 1px solid var(--pico-muted-border-color);
  border-radius: var(--pico-border-radius);

  button {
    border: 0;

    &.active {
      background: color-mix(in srgb, var(--pico-primary) 18%, transparent);
      color: var(--pico-primary);
    }
  }
}

.plants {
  border: 1px solid var(--pico-muted-border-color);

  .count {
    margin-left: 0.3rem;
    padding: 0 0.35rem;
    border-radius: 999px;
    background: rgba(245, 197, 66, 0.18);
    color: #f5c542;
    font-size: 0.7rem;
  }
}

.preview {
  display: inline-flex;
  align-items: center;
  gap: 0.35rem;
  margin: 0;
  font-size: 0.8rem;
  cursor: pointer;

  input { margin: 0; }
}

.shown {
  margin-left: auto;
  color: var(--pico-muted-color);
  font-size: 0.75rem;
}

.group {
  overflow: hidden;
  border: 1px solid var(--pico-muted-border-color);
  border-radius: var(--pico-border-radius);
}

.group-header {
  display: flex;
  align-items: center;
  gap: 0.6rem;
  padding: 0.5rem 0.75rem;
  background: color-mix(in srgb, var(--pico-primary) 6%, transparent);
  font-size: 0.85rem;

  strong { font-weight: 600; }
}

.barycentre {
  display: inline-flex;
  width: 22px;
  justify-content: center;
  color: var(--pico-muted-color);
}

.muted { color: var(--pico-muted-color); font-size: 0.78rem; }

.row {
  &.filtered-out { opacity: 0.4; }

  display: grid;
  grid-template-columns: minmax(7rem, 9rem) minmax(8rem, 13rem) 1fr 5rem 5.5rem;
  align-items: center;
  gap: 0.75rem;
  padding: 0.35rem 0.75rem;
  border-top: 1px solid color-mix(in srgb, var(--pico-muted-border-color) 60%, transparent);
  font-size: 0.85rem;

  &:hover { background: color-mix(in srgb, var(--pico-primary) 5%, transparent); }
  &.unscanned { opacity: 0.55; }
  &.has-bio { padding-bottom: 0.55rem; }
}

.exobio-lines {
  grid-column: 1 / -1;
  padding: 0.35rem 0.6rem;
  border-left: 2px solid rgba(62, 207, 142, 0.35);
  background: rgba(62, 207, 142, 0.04);
  border-radius: 0 var(--pico-border-radius) var(--pico-border-radius) 0;
}

.here { color: #5fd4ff; }

.name {
  display: flex;
  align-items: center;
  gap: 0.45rem;
  font-weight: 600;
  white-space: nowrap;
}

.moon {
  margin-right: -0.2rem;
  color: var(--pico-muted-color);
  font-size: 0.8rem;
}

.type {
  overflow: hidden;
  color: var(--pico-muted-color);
  text-overflow: ellipsis;
  white-space: nowrap;
}

.signals {
  display: flex;
  flex-wrap: wrap;
  gap: 0.3rem;
}

.chip {
  display: inline-flex;
  align-items: center;
  gap: 0.2rem;
  padding: 0.05rem 0.45rem;
  border-radius: 999px;
  font-size: 0.74rem;
  font-weight: 600;

  &.bio { background: rgba(62, 207, 142, 0.15); color: #3ecf8e; }
  &.geo { background: rgba(240, 160, 64, 0.15); color: #f0a040; }
  &.terra { background: rgba(108, 182, 255, 0.15); color: #6cb6ff; }
  &.first { background: rgba(245, 197, 66, 0.15); color: #f5c542; }
  &.foot { background: rgba(127, 127, 127, 0.15); color: var(--pico-muted-color); }
  // Couleur d'Elite Nexus pour un premier pas possible.
  &.foot.untouched { background: rgba(191, 90, 242, 0.2); color: #bf5af2; }
  &.first-map { background: rgba(108, 182, 255, 0.15); color: #6cb6ff; }
}

.known {
  opacity: 0.55;
  font-size: 0.85em;
}


.value {
  font-size: 0.85em;
  font-variant-numeric: tabular-nums;
  text-align: right;
}

.distance {
  margin-left: auto;
  color: var(--pico-muted-color);
  font-size: 0.8rem;
  font-variant-numeric: tabular-nums;
  text-align: right;
  white-space: nowrap;
}

.empty {
  margin: 0;
  padding: 1.5rem 0;
  color: var(--pico-muted-color);
  text-align: center;
  font-size: 0.85rem;
}
</style>
