<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import LinkViewer from '@/components/ui/LinkViewer.vue'
import { errorMessage } from '@/services/errorMessage'
import { formatRelativeTime } from '@/utils/formatRelativeTime'
import { copyText } from '@/modules/EliteDangerous/itinerary/utils/itineraryClipboard'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { displayName } from '@/modules/EliteDangerous/shared/utils/displayName'
import { fetchNearestInhabitedSystem } from '@/modules/EliteDangerous/system/fetch/galaxy.fetch'
import { fetchModuleSellers } from '../fetch/outfitting.fetch'
import type { ModuleSellers } from '../types/outfitting.types'
import { inaraSearchUrl } from '../utils/inaraSearch'
import { modulesToBuy, sellerLines, symbolsOf, unsearchedModules, unsoldModules } from '../utils/moduleSellers'
import type { NewModule } from '../utils/newModules'
import { moduleVariant } from '../utils/shipBuild'

// Où acheter les nouveaux modules, autour du commandant. automatic : cherche une fois à l'ouverture, ensuite au bouton.
const props = defineProps<{ modules: NewModule[]; automatic: boolean }>()

const navigation = useNavigationStore()
const found = ref<ModuleSellers | null>(null)
// Modules et système de la dernière recherche : un changement depuis se voit.
const searched = ref<{ modules: NewModule[]; from: string } | null>(null)
const failure = ref<string | null>(null)
const searching = ref(false)

const wanted = computed(() => modulesToBuy(props.modules))
const unsearched = computed(() => unsearchedModules(props.modules))
const wantedKey = computed(() => symbolsOf(wanted.value).sort().join())
const outdated = computed(() => searched.value !== null && symbolsOf(searched.value.modules).sort().join() !== wantedKey.value)
const lines = computed(() => found.value && searched.value ? sellerLines(found.value.stations, searched.value.modules) : [])
const complete = computed(() => lines.value.length > 0 && lines.value[0].lacks.length === 0)
const unsold = computed(() => searched.value ? unsoldModules(lines.value, searched.value.modules) : [])
// Un module introuvable partout n'est cité qu'une fois, sous la liste.
const soldElsewhere = (lacks: NewModule[]) => lacks.filter(line => !unsold.value.includes(line))
const ambiguous = computed(() => (searched.value?.modules ?? []).filter(line => found.value?.ambiguous.includes(line.module.item.toLowerCase())))

const names = (list: NewModule[]) => list.map(({ module }) => `${displayName(module)} ${moduleVariant(module)}`).join(', ')

async function search(refresh: boolean) {
  const from = navigation.currentSystem
  if (!from || wanted.value.length === 0 || searching.value) return
  const modules = wanted.value
  searching.value = true
  failure.value = null
  try {
    found.value = (await fetchModuleSellers(symbolsOf(modules), from, refresh)).data
    searched.value = { modules, from: from.name }
  } catch (error) {
    failure.value = errorMessage(error, 'Erreur lors de la recherche des stations')
  } finally {
    searching.value = false
  }
}

const openingInara = ref(false)
const inara = ref<{ url: string; label: string } | null>(null)

// Page d'Inara : plus de stations, mais aucune dès qu'un des modules est introuvable.
async function openInara(modules: NewModule[], fleetCarriers: boolean) {
  const from = navigation.currentSystem
  if (!from || openingInara.value) return
  openingInara.value = true
  failure.value = null
  try {
    // Inara ignore les systèmes éloignés des zones habitées : le système habité le plus proche sert de départ.
    const start = await fetchNearestInhabitedSystem(from) ?? { name: from.name, distance: 0 }
    const { default: ids } = await import('../data/inaraModules.json')
    const url = inaraSearchUrl(symbolsOf(modules), ids, start.name, fleetCarriers)
    if (url) inara.value = { url, label: `Inara · autour de ${start.name}, à ${Math.round(start.distance)} al de toi · ${names(modules)}` }
    else failure.value = 'Inara ne connaît pas ces modules'
  } catch (error) {
    failure.value = errorMessage(error, 'Erreur lors de l\'ouverture d\'Inara')
  } finally {
    openingInara.value = false
  }
}

const openInaraSearch = () => openInara(wanted.value.filter(line => !symbolsOf(unsold.value).includes(line.module.item.toLowerCase())), false)

// La position n'est connue qu'une fois le journal lu.
let opened = false
watch([() => navigation.currentSystem, wantedKey], () => {
  if (opened || !props.automatic || !navigation.currentSystem || wanted.value.length === 0) return
  opened = true
  void search(false)
}, { immediate: true })
</script>

<template>
  <div v-if="wanted.length > 0" class="sellers" :aria-busy="searching ? 'true' : undefined">
    <div class="head">
      <h5>
        Où acheter
        <template v-if="searched"> · autour de {{ searched.from }}</template>
        <template v-if="complete"> · <span class="ready">stations qui vendent {{ unsearched.length > 0 ? 'tout le reste' : 'tout' }}</span></template>
        <template v-else-if="lines.length > 0"> · la plus proche pour chaque module</template>
      </h5>
      <button v-if="navigation.currentSystem && unsold.length < wanted.length" type="button" class="option action inara" :disabled="openingInara" @click="openInaraSearch">
        <i class="mdi mdi-open-in-new" aria-hidden="true" /> Voir sur Inara
      </button>
      <button type="button" class="option action" :disabled="searching || !navigation.currentSystem" @click="search(searched !== null)">
        <i class="mdi mdi-refresh" aria-hidden="true" /> {{ searched ? 'Rafraîchir' : 'Chercher les stations' }}
      </button>
    </div>

    <p v-if="!navigation.currentSystem" class="note">Position inconnue : Tools la lit dans le journal du jeu, dans l'application.</p>
    <p v-if="unsearched.length > 0" class="note"><span class="lacking">Non cherché</span> (préconçu) : {{ names(unsearched) }}</p>
    <p v-if="failure" class="note warning">{{ failure }}</p>
    <p v-if="outdated" class="note warning">Les modules ont changé depuis cette recherche.</p>

    <ul>
      <li v-for="{ seller, lacks } in lines" :key="`${seller.system}-${seller.station}`">
        <span class="place">
          <i class="mdi mdi-map-marker-outline" aria-hidden="true" />
          <strong>{{ seller.station }}</strong> ·
          <button type="button" class="system" title="Copier le nom du système" @click="copyText(seller.system)">{{ seller.system }}<i class="mdi mdi-content-copy" aria-hidden="true" /></button>
          · {{ Math.round(seller.distance) }} al
          <small>(<template v-if="seller.pad">pad {{ seller.pad }}, </template>{{ Math.round(seller.distanceToArrival).toLocaleString('fr-FR') }} ls de l'étoile<template v-if="seller.readAt">, relevé {{ formatRelativeTime(seller.readAt) }}</template>)</small>
        </span>
        <span v-if="soldElsewhere(lacks).length > 0"><span class="lacking">Manque</span> {{ names(soldElsewhere(lacks)) }}</span>
      </li>
    </ul>

    <p v-if="unsold.length > 0" class="note"><span class="lacking">Aucune station trouvée</span> pour
      <template v-for="(line, index) in unsold" :key="line.module.key"><template v-if="index > 0">, </template><button type="button" class="system" title="Chercher sur Inara, fleet carriers compris" @click="openInara([line], true)">{{ names([line]) }}<i class="mdi mdi-open-in-new" aria-hidden="true" /></button></template>
    </p>
    <p v-if="ambiguous.length > 0" class="note">Peut-être seulement en version préconçue, à vérifier sur place : {{ names(ambiguous) }}</p>

    <Teleport to="body">
      <LinkViewer v-if="inara" :url="inara.url" :label="inara.label" @close="inara = null" />
    </Teleport>
  </div>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

.sellers {
  margin-top: 0.6rem;
  padding-top: 0.5rem;
  font-size: 0.82rem;
  border-top: 1px solid var(--pico-muted-border-color);
}

.head { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: 0.3rem 0.75rem; }
.head h5 { margin: 0; }
.head .inara { margin-left: auto; }

ul { margin: 0; padding: 0; }

li {
  display: grid;
  gap: 0.1rem;
  margin: 0;
  padding: 0.35rem 0.4rem;
  list-style: none;
  overflow-wrap: anywhere;
  border-bottom: 1px solid var(--pico-muted-border-color);

  &:last-child { border-bottom: none; }
}

.note { margin: 0.3rem 0 0; font-size: 0.78rem; }
.note:not(.warning), .place small { color: var(--pico-muted-color); }

.place > .mdi { margin-right: 0.25rem; color: var(--pico-primary); }
.place strong { font-weight: 700; }

.system {
  width: auto;
  margin: 0;
  padding: 0;
  color: inherit;
  font-size: inherit;
  line-height: inherit;
  background: none;
  border: none;
  box-shadow: none;

  .mdi { margin-left: 0.25rem; color: var(--pico-muted-color); }
  &:hover { color: var(--pico-primary); }
}
</style>
