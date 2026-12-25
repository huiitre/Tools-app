<script setup lang="ts">
import { computed, ref } from 'vue'
import toast from '@/services/toast'
import { copyText } from '@/modules/EliteDangerous/itinerary/utils/itineraryClipboard'
import { useFleetCarrierStore } from '../store/fleetCarrier.store'
import type { FleetCarrier } from '../types/fleetCarrier.types'
import { formatLy, formatTonnes } from '../utils/carrierRoute'

// Itinéraire du carrier : un seul à la fois, il avance seul et s'efface à l'arrivée.
const props = defineProps<{ carrier: FleetCarrier }>()

const store = useFleetCarrierStore()
const busy = ref(false)
const fileInput = ref<HTMLInputElement | null>(null)

const route = computed(() => props.carrier.route)
const remaining = computed(() => {
  if (!route.value) return null
  const steps = route.value.steps.slice(route.value.currentIndex + 1)
  return { count: steps.length, distance: steps.reduce((total, item) => total + item.step.distanceLy, 0) }
})

const messageOf = (e: unknown, fallback: string) => e instanceof Error && e.message ? e.message : fallback

async function onFile(event: Event) {
  const input = event.target as HTMLInputElement
  const file = input.files?.[0]
  // Vidé tout de suite : choisir deux fois le même fichier doit fonctionner.
  input.value = ''
  if (!file) return
  if (route.value && !confirm("Remplacer l'itinéraire en cours du fleet carrier ?")) return
  busy.value = true
  try {
    await store.importRoute(props.carrier.id, file)
    toast.success('Itinéraire du fleet carrier importé')
  } catch (e) {
    toast.error(messageOf(e, "Erreur lors de l'import"))
  } finally {
    busy.value = false
  }
}

async function abandon() {
  if (!confirm("Annuler l'itinéraire du fleet carrier ?")) return
  busy.value = true
  try {
    await store.abandonRoute(props.carrier.id)
    toast.success('Itinéraire annulé')
  } catch (e) {
    toast.error(messageOf(e, "Erreur lors de l'annulation"))
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <section class="card">
    <header class="route-header">
      <h4><i class="mdi mdi-map-marker-path" aria-hidden="true" />Itinéraire</h4>
      <span v-if="remaining" class="muted">{{ remaining.count }} saut{{ remaining.count > 1 ? 's' : '' }} restant{{ remaining.count > 1 ? 's' : '' }} · {{ formatLy(remaining.distance) }}</span>
      <div class="actions">
        <button v-if="route" type="button" class="outline secondary" :disabled="busy" @click="abandon">Annuler l'itinéraire</button>
        <button type="button" :aria-busy="busy" :disabled="busy" @click="fileInput?.click()">{{ route ? 'Remplacer' : 'Importer' }}</button>
        <input ref="fileInput" type="file" accept=".json" hidden aria-label="Fichier de l'itinéraire" @change="onFile" />
      </div>
    </header>

    <p v-if="!route" class="muted">
      Aucun itinéraire. <router-link :to="{ name: 'elite_dangerous_search_carrier' }">Calcule-le</router-link> ou importe l'export JSON du « Fleet Carrier Router » de Spansh.
    </p>
    <div v-else class="table-wrap">
      <table>
        <thead>
          <tr><th>#</th><th>Système</th><th class="number">Distance</th><th class="number">Tritium du saut</th><th class="number">Reste à l'arrivée</th><th>Ravitaillement</th></tr>
        </thead>
        <tbody>
          <tr
            v-for="(item, index) in route.steps"
            :key="index"
            :class="{ done: index < route.currentIndex, current: index === route.currentIndex, next: index === route.currentIndex + 1 }"
          >
            <td>{{ index }}</td>
            <td>
              <button type="button" class="system" title="Copier le nom du système" @click="copyText(item.step.systemName)">{{ item.step.systemName }}</button>
              <small v-if="index === route.currentIndex" class="tag">Carrier ici</small>
              <small v-else-if="index === route.currentIndex + 1" class="tag">Prochain</small>
              <small v-if="item.step.isStop && index > 0 && index < route.steps.length - 1" class="tag">Étape</small>
            </td>
            <td class="number">{{ index === 0 ? '—' : formatLy(item.step.distanceLy) }}</td>
            <td class="number">{{ item.tritium && index > 0 ? formatTonnes(item.tritium.needed) : '—' }}</td>
            <td class="number" :class="{ short: item.tritium && !item.tritium.sufficient }">
              <template v-if="!item.tritium">—</template>
              <template v-else-if="item.tritium.remaining !== null">{{ formatTonnes(item.tritium.remaining) }}</template>
              <template v-else>Insuffisant</template>
            </td>
            <td>
              <span v-if="route.steps[index + 1]?.tritium?.fromHold" class="refill">Verser {{ formatTonnes(route.steps[index + 1].tritium!.fromHold) }} de la soute</span>
              <span v-if="item.step.mustRestock" class="restock">Plein à faire ({{ formatTonnes(item.step.restockTonnes) }})</span>
              <span v-if="item.step.hasIcyRing" class="muted" title="Tritium minable sur place"> Anneau glacé{{ item.step.isPristine ? ', réserves intactes' : '' }}</span>
            </td>
          </tr>
        </tbody>
      </table>
    </div>
    <p v-if="route" class="muted note">Le reste suppose le réservoir refait avec la soute et aux étapes de ravitaillement, avec le chargement actuel du carrier.</p>
  </section>
</template>

<style lang="scss" scoped>
.route-header {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.75rem;
  margin-bottom: 0.75rem;

  h4 { margin: 0 !important; }
}

.actions {
  display: flex;
  gap: 0.5rem;
  margin-left: auto;

  button { width: auto; margin: 0; padding: 0.3rem 0.75rem; font-size: 0.8rem; }
}

.table-wrap { overflow-x: auto; }

table { margin: 0; font-size: 0.82rem; }
th, td { padding: 0.35rem 0.6rem; }
.number { text-align: right; font-variant-numeric: tabular-nums; }

.done { opacity: 0.45; }
.current td { background: color-mix(in srgb, var(--pico-primary) 10%, transparent); }
.next td, .next .system, .current .system { font-weight: 700; }

.system {
  width: auto;
  margin: 0;
  padding: 0;
  background: none;
  border: none;
  color: inherit;
  font-size: inherit;
  white-space: nowrap;
  cursor: copy;

  &:hover { text-decoration: underline; }
}

.tag { margin-left: 0.5rem; color: var(--pico-primary); }
.short { color: #e5484d; font-weight: 600; }
.refill { font-weight: 600; }
.restock { color: #d9822b; font-weight: 600; }
p { margin: 0; }
.note { margin-top: 0.5rem; }
</style>
