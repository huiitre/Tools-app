<script setup lang="ts">
import { knownFromTitle } from '@/modules/EliteDangerous/system/utils/knownBodies'
import { arrivalStarClass, isFirstDiscovery } from '@/modules/EliteDangerous/system/utils/currentSystem'
import type { CurrentSystem } from '@/modules/EliteDangerous/system/types/system.types'
import type { BodyExobiology } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'
import ExobioLines from '@/modules/EliteDangerous/exobiology/components/ExobioLines.vue'
import ArrivalStar from './ArrivalStar.vue'
import { bodyTypeLabel, formatLs } from '../bodyLabels'
import { bodyValueAfterMapping, firstMappingPossible } from '../utils/bodyValue'
import { formatCredits } from '@/modules/EliteDangerous/shared/utils/formatCredits'

// Astres du système courant pour l'overlay : une ligne par astre, espèces dessous, sans store.
withDefaults(defineProps<{
  system: CurrentSystem | null
  // Par identifiant d'astre ; absent = pas de biologie.
  exobiology: Record<number, BodyExobiology>
  // Astres retenus par le filtre de la page.
  shownBodyIds: number[]
  // Astre dont le commandant est proche (croisière orbitale, surface) ; null sinon.
  nearbyBodyId: number | null
  showHeader?: boolean
}>(), { showHeader: true })
</script>

<template>
  <div class="system-bodies">
    <template v-if="system">
      <div v-if="showHeader" class="header">
        <strong>
          <i v-if="isFirstDiscovery(system)" class="mdi mdi-star-four-points first-system" title="Première découverte : un astre n'avait jamais été découvert" />
          {{ system.name }}
        </strong>
        <ArrivalStar v-if="arrivalStarClass(system)" :star-class="arrivalStarClass(system)!" class="arrival" />
        <span class="muted">
          {{ system.bodies.filter(b => b.kind).length }}<template v-if="system.bodyCount !== null"> / {{ system.bodyCount }}</template> astres
          <template v-if="system.allBodiesFound"> · tous trouvés</template>
          <template v-else-if="system.bodyCount === null"> · scan de découverte à faire</template>
          <template v-if="shownBodyIds.length < system.bodies.length"> · {{ shownBodyIds.length }} affichés</template>
        </span>
      </div>
      <ul>
        <li v-for="body in system.bodies.filter(item => shownBodyIds.includes(item.bodyId))" :key="body.bodyId" :class="{ star: body.kind === 'star' }">
          <div class="line">
            <span class="body-name">{{ body.shortName }} <i v-if="body.bodyId === nearbyBodyId" class="mdi mdi-account here" title="Tu es ici" aria-label="Tu es ici" /> <i v-if="body.knownFrom" class="mdi mdi-cloud-outline known" :title="knownFromTitle(body.knownFrom)" :aria-label="knownFromTitle(body.knownFrom)" /></span>
            <span class="body-type">{{ bodyTypeLabel(body) }}</span>
            <span class="tags">
              <span v-if="body.landable" :class="['tag', 'foot', { untouched: body.details?.wasFootfalled === false }]" :title="body.details?.wasFootfalled === false ? 'Atterrissable, personne n\'y a encore débarqué' : 'Atterrissable'"><i class="mdi mdi-shoe-print" /></span>
              <span v-if="body.biologicalSignals" class="tag bio">
                <i class="mdi mdi-leaf" /> {{ body.biologicalSignals }}
              </span>
              <span v-if="body.geologicalSignals" class="tag geo"><i class="mdi mdi-volcano" /> {{ body.geologicalSignals }}</span>
              <span v-if="body.terraformable" class="tag terra" title="Terraformable">T</span>
              <span v-if="body.wasDiscovered === false" class="tag first" title="Jamais découvert"><i class="mdi mdi-star-four-points" /></span>
              <span v-if="firstMappingPossible(body)" class="tag first-map" title="Personne ne l'a cartographiée : bonus du premier DSS">DSS</span>
            </span>
            <span class="value" :title="body.kind === 'planet' ? 'Valeur après DSS' : 'Valeur du scan'">{{ bodyValueAfterMapping(body) === null ? '' : formatCredits(bodyValueAfterMapping(body)!) }}</span>
            <span class="distance">{{ formatLs(body.distanceLs) }}</span>
          </div>
          <ExobioLines v-if="exobiology[body.bodyId]" class="exobio-lines" :exobiology="exobiology[body.bodyId]" compact />
        </li>
      </ul>
    </template>
    <div v-else class="muted">Système inconnu : lance le jeu ou fais un saut.</div>
  </div>
</template>

<style lang="scss" scoped>
.system-bodies {
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.first-system { color: #f5c542; }

.header {
  display: flex;
  flex-wrap: wrap;
  align-items: baseline;
  gap: 0 0.75rem;
  white-space: nowrap;
}

.arrival { font-size: 0.85em; }

.muted { opacity: 0.6; font-size: 0.85em; }

ul {
  margin: 0;
  padding: 0;
  list-style: none;
}

li {
  margin: 0;
  padding: 0;
  list-style: none;

  &.star .body-type { opacity: 0.55; }
}

// Une ligne par astre, jamais de retour à la ligne : le type se coupe s'il manque de place.
.line {
  display: grid;
  grid-template-columns: 3.6rem minmax(0, 1fr) auto 3.8rem 4.2rem;
  align-items: center;
  gap: 0.5rem;
  min-height: 19px;
  white-space: nowrap;
}

.body-name { overflow: hidden; font-weight: 600; text-overflow: ellipsis; }

.here { color: #5fd4ff; }

.body-type {
  overflow: hidden;
  opacity: 0.85;
  text-overflow: ellipsis;
}

.tags {
  display: flex;
  align-items: center;
  gap: 0.25rem;
}

.tag {
  padding: 0 0.35em;
  border-radius: 4px;
  background: rgba(127, 127, 127, 0.2);
  font-size: 0.8em;

  &.bio { background: rgba(62, 207, 142, 0.2); color: #3ecf8e; font-weight: 600; }
  &.geo { background: rgba(240, 160, 64, 0.2); color: #f0a040; }
  &.terra { background: rgba(108, 182, 255, 0.2); color: #6cb6ff; font-weight: 700; }
  &.first { background: rgba(245, 197, 66, 0.2); color: #f5c542; }
  &.foot { background: rgba(127, 127, 127, 0.15); color: var(--pico-muted-color); }
  // Couleur d'Elite Nexus pour un premier pas possible.
  &.foot.untouched { background: rgba(191, 90, 242, 0.2); color: #bf5af2; }
  &.first-map { background: rgba(108, 182, 255, 0.2); color: #6cb6ff; }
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
  opacity: 0.6;
  font-size: 0.85em;
  text-align: right;
}

.exobio-lines {
  margin: 1px 0 4px 2.8rem;
  padding-left: 0.5rem;
  border-left: 2px solid rgba(62, 207, 142, 0.4);
}
</style>
