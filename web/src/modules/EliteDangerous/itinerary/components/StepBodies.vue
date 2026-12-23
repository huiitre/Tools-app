<script setup lang="ts">
import type { ItineraryBody } from '../types/itinerary.types'
import { copyText } from '../utils/itineraryClipboard'
import { formatCr, formatLightSeconds } from '../utils/itineraryFormat'
import { bodySpeciesValue } from '../utils/itineraryStats'

defineProps<{
  bodies: ItineraryBody[]
  doneIds: number[]
  // Seules les planètes de l'étape en cours se cochent.
  editable: boolean
  showSpecies: boolean
}>()

const emit = defineEmits<{
  (e: 'toggle', bodyId: number, checked: boolean): void
}>()

function subtypeClass(subtype: string) {
  const s = (subtype || '').toLowerCase()
  if (s.includes('water')) return 'type-ww'
  if (s.includes('high metal')) return 'type-hmc'
  return 'type-other'
}
</script>

<template>
  <div class="bodies-wrap">
    <table>
      <thead>
        <tr>
          <th class="col-check" />
          <th>Planète</th>
          <th v-if="!showSpecies">Type</th>
          <th>Distance</th>
          <th v-if="!showSpecies">Val. Scan</th>
          <th v-if="!showSpecies">Val. Map</th>
          <th v-if="showSpecies">Val. Bio</th>
          <th v-if="showSpecies">Biologiques</th>
        </tr>
      </thead>
      <tbody>
        <tr
          v-for="body in bodies"
          :key="body.id64"
          :class="{ 'body-done': doneIds.includes(body.id64) }"
        >
          <td class="col-check">
            <input
              type="checkbox"
              class="body-check"
              :checked="doneIds.includes(body.id64)"
              :disabled="!editable"
              @change="emit('toggle', body.id64, ($event.target as HTMLInputElement).checked)"
              @click.stop
            />
          </td>
          <td>
            <span
              class="body-name copyable"
              :title="'Cliquer pour copier : ' + body.name"
              @click="copyText(body.name)"
            >{{ body.name }}</span>
          </td>
          <td v-if="!showSpecies">
            <span class="subtype-pill" :class="subtypeClass(body.subtype)">{{ body.subtype || '—' }}</span>
            <span v-if="body.is_terraformable" class="terra-badge" title="Terraformable">T</span>
          </td>
          <td class="c-muted">{{ formatLightSeconds(body.distance_to_arrival) }}</td>
          <td v-if="!showSpecies" class="c-scan">{{ formatCr(body.estimated_scan_value) }}</td>
          <td v-if="!showSpecies" class="c-map">{{ formatCr(body.estimated_mapping_value) }}</td>
          <td v-if="showSpecies" class="c-bio">{{ formatCr(bodySpeciesValue(body)) }}</td>
          <td v-if="showSpecies" class="c-landmarks">
            <span
              v-for="lm in body.landmarks"
              :key="lm.subtype"
              class="landmark-pill"
            >{{ lm.subtype }} ×{{ lm.count }}</span>
          </td>
        </tr>
      </tbody>
    </table>
  </div>
</template>

<style lang="scss" scoped>
.copyable {
  cursor: pointer;
  transition: color 0.15s;
  &:hover { color: var(--pico-primary); }
}

/* ── BODIES ─── */
.bodies-wrap {
  border-top: 1px solid var(--pico-card-border-color);
  overflow-x: auto;

  table {
    width: 100%;
    border-collapse: collapse;
    font-size: 0.82rem;
    margin: 0;
  }

  thead th {
    padding: 0.4rem 0.75rem;
    font-size: 0.68rem;
    font-weight: 600;
    color: var(--pico-muted-color);
    text-transform: uppercase;
    letter-spacing: 0.05em;
    background: var(--pico-background-color);
    border-bottom: 1px solid var(--pico-card-border-color);
    text-align: left;
  }

  tbody tr {
    border-bottom: 1px solid var(--pico-card-border-color);
    transition: background 0.1s;
    &:last-child { border-bottom: none; }
    &:hover { background: var(--pico-card-sectioning-background-color); }

    &.body-done td:not(.col-check) {
      opacity: 0.35;
      text-decoration: line-through;
    }
  }

  td { padding: 0.45rem 0.75rem; vertical-align: middle; }
}

.col-check {
  width: 36px;
  text-align: center;
}

.body-check {
  width: 13px;
  height: 13px;
  margin: 0;
  cursor: pointer;
}

.body-name { font-weight: 500; }

.subtype-pill {
  font-size: 0.68rem;
  padding: 0.1rem 0.45rem;
  border-radius: 0.75rem;
  font-weight: 600;
  white-space: nowrap;

  &.type-ww    { background: rgba(62,166,224,0.1); color: #3ea6e0; border: 1px solid rgba(62,166,224,0.2); }
  &.type-hmc   { background: rgba(200,120,32,0.1); color: #c87820; border: 1px solid rgba(200,120,32,0.2); }
  &.type-other { background: rgba(136,136,204,0.1); color: #9999cc; border: 1px solid rgba(136,136,204,0.2); }
}

.terra-badge {
  margin-left: 0.3rem;
  font-size: 0.62rem;
  padding: 0.1rem 0.3rem;
  border-radius: 0.15rem;
  background: rgba(62,207,142,0.1);
  color: #3ecf8e;
  border: 1px solid rgba(62,207,142,0.2);
  font-weight: 700;
}

.c-muted { color: var(--pico-muted-color); }
.c-scan  { color: var(--pico-muted-color); }
.c-map   { color: var(--pico-primary); font-weight: 600; }
.c-bio   { color: #3ecf8e; font-weight: 600; }

.c-landmarks { min-width: 160px; }

.landmark-pill {
  display: inline-block;
  font-size: 0.68rem;
  padding: 0.1rem 0.45rem;
  border-radius: 0.75rem;
  font-weight: 600;
  white-space: nowrap;
  margin: 0.1rem 0.2rem 0.1rem 0;
  background: rgba(62, 207, 142, 0.1);
  color: #3ecf8e;
  border: 1px solid rgba(62, 207, 142, 0.2);
}
</style>
