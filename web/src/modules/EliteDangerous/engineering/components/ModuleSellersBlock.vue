<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import LinkViewer from '@/components/ui/LinkViewer.vue'
import { errorMessage } from '@/services/errorMessage'
import { formatRelativeTime } from '@/utils/formatRelativeTime'
import { copyText } from '@/modules/EliteDangerous/itinerary/utils/itineraryClipboard'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { displayName } from '@/modules/EliteDangerous/shared/utils/displayName'
import { useVisitsStore } from '@/modules/EliteDangerous/search/store/visits.store'
import { shipTypeLabel } from '@/modules/EliteDangerous/ship/utils/shipNames'
import { fetchModuleSellers } from '../fetch/outfitting.fetch'
import type { ModuleSellers } from '../types/outfitting.types'
import { inaraSite } from '../searchSites/inaraSite'
import { SEARCH_SITES } from '../searchSites/searchSites'
import type { SearchSite } from '../searchSites/searchSite.types'
import { spanshSite } from '../searchSites/spanshSite'
import { modulesToBuy, sellerLines, symbolsOf, unsearchedModules, unsoldItems, wantedModule, wantedShip, type WantedItem } from '../utils/moduleSellers'
import type { NewModule } from '../utils/newModules'
import { moduleVariant } from '../utils/shipBuild'

// Où acheter les nouveaux modules, autour du commandant. ship : vaisseau à acheter avec eux, null s'il est déjà possédé.
// automatic : cherche une fois à l'ouverture, ensuite au bouton.
const props = defineProps<{ modules: NewModule[]; ship: string | null; automatic: boolean }>()

const navigation = useNavigationStore()
const visits = useVisitsStore()
const found = ref<ModuleSellers | null>(null)
// Objets et système de la dernière recherche : un changement depuis se voit.
const searched = ref<{ items: WantedItem[]; from: string } | null>(null)
const failure = ref<string | null>(null)
const searching = ref(false)

const moduleLabel = ({ module }: NewModule) => `${displayName(module)} ${moduleVariant(module)}`
const wanted = computed(() => [
  ...(props.ship ? [wantedShip(props.ship, shipTypeLabel(props.ship))] : []),
  ...modulesToBuy(props.modules).map(line => wantedModule(line, moduleLabel(line))),
])
const unsearched = computed(() => unsearchedModules(props.modules))
const wantedKey = computed(() => symbolsOf(wanted.value).sort().join())
const outdated = computed(() => searched.value !== null && symbolsOf(searched.value.items).sort().join() !== wantedKey.value)
const lines = computed(() => found.value && searched.value ? sellerLines(found.value.stations, searched.value.items, visits.hasVisited) : [])
const complete = computed(() => lines.value.length > 0 && lines.value[0].lacks.length === 0)
const unsold = computed(() => searched.value ? unsoldItems(lines.value, searched.value.items) : [])
// Un objet introuvable partout n'est cité qu'une fois, sous la liste.
const soldElsewhere = (lacks: WantedItem[]) => lacks.filter(item => !unsold.value.includes(item))
const ambiguous = computed(() => (searched.value?.items ?? []).filter(item => found.value?.ambiguous.includes(item.symbol)))

const names = (items: WantedItem[]) => items.map(item => item.label).join(', ')

async function search(refresh: boolean) {
  const from = navigation.currentSystem
  if (!from || wanted.value.length === 0 || searching.value) return
  const items = wanted.value
  searching.value = true
  failure.value = null
  try {
    found.value = (await fetchModuleSellers(items, from, refresh)).data
    searched.value = { items, from: from.name }
  } catch (error) {
    failure.value = errorMessage(error, 'Erreur lors de la recherche des stations')
  } finally {
    searching.value = false
  }
}

const opening = ref(false)
const page = ref<{ url: string; label: string } | null>(null)

// Page du site : plus de stations, mais aucune dès qu'un des objets est introuvable.
async function openSite(site: SearchSite, items: WantedItem[], fleetCarriers: boolean) {
  const from = navigation.currentSystem
  if (!from || opening.value) return
  opening.value = true
  failure.value = null
  try {
    const found = await site.open({ items, from, fleetCarriers })
    if (found) page.value = { url: found.url, label: `${site.name} · autour de ${found.around} · ${names(found.searched)}` }
    else failure.value = `${site.name} ne connaît rien de cette recherche`
  } catch (error) {
    failure.value = errorMessage(error, `Erreur lors de l'ouverture de ${site.name}`)
  } finally {
    opening.value = false
  }
}

const findable = computed(() => wanted.value.filter(item => !symbolsOf(unsold.value).includes(item.symbol)))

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
        <template v-if="complete"> · <span class="ready">stations qui vendent {{ unsearched.length > 0 ? 'tout le reste' : 'tout' }}{{ ship ? ', vaisseau compris' : '' }}</span></template>
        <template v-else-if="lines.length > 0"> · la plus proche pour chaque achat</template>
      </h5>
      <div class="actions">
        <template v-if="navigation.currentSystem && findable.length > 0">
          <button v-for="site in SEARCH_SITES" :key="site.name" type="button" class="option action" :disabled="opening" @click="openSite(site, findable, false)">
            <i class="mdi mdi-open-in-new" aria-hidden="true" /> Voir sur {{ site.name }}
          </button>
        </template>
        <button type="button" class="option action" :disabled="searching || !navigation.currentSystem" @click="search(searched !== null)">
          <i class="mdi mdi-refresh" aria-hidden="true" /> {{ searched ? 'Rafraîchir' : 'Chercher les stations' }}
        </button>
      </div>
    </div>

    <p v-if="!navigation.currentSystem" class="note">Position inconnue : Tools la lit dans le journal du jeu, dans l'application.</p>
    <p v-if="unsearched.length > 0" class="note"><span class="lacking">Non cherché</span> (préconçu) : {{ unsearched.map(moduleLabel).join(', ') }}</p>
    <p v-if="failure" class="note warning">{{ failure }}</p>
    <p v-if="outdated" class="note warning">La liste a changé depuis cette recherche.</p>

    <ul>
      <li v-for="{ seller, permitRequired, lacks } in lines" :key="`${seller.system}-${seller.station}`">
        <span class="place">
          <i class="mdi mdi-map-marker-outline" aria-hidden="true" />
          <strong>{{ seller.station }}</strong> ·
          <button type="button" class="system" title="Copier le nom du système" @click="copyText(seller.system)">{{ seller.system }}<i class="mdi mdi-content-copy" aria-hidden="true" /></button>
          · {{ Math.round(seller.distance) }} al
          <small>(<template v-if="seller.pad">pad {{ seller.pad }}, </template>{{ Math.round(seller.distanceToArrival).toLocaleString('fr-FR') }} ls de l'étoile<template v-if="seller.readAt">, relevé {{ formatRelativeTime(seller.readAt) }}</template>)</small>
          <template v-if="permitRequired"> · <span class="lacking" title="Tu n'es jamais allé dans ce système : sans son permis, le jeu refuse l'itinéraire">permis requis</span></template>
        </span>
        <span v-if="soldElsewhere(lacks).length > 0"><span class="lacking">Manque</span> {{ names(soldElsewhere(lacks)) }}</span>
      </li>
    </ul>

    <p v-if="unsold.length > 0" class="note"><span class="lacking">Aucune station trouvée</span> pour
      <template v-for="(item, index) in unsold" :key="item.symbol"><template v-if="index > 0">, </template><button type="button" class="system" title="Chercher aussi chez les fleet carriers" @click="openSite(item.ship ? spanshSite : inaraSite, [item], true)">{{ item.label }}<i class="mdi mdi-open-in-new" aria-hidden="true" /></button></template>
    </p>
    <p v-if="ambiguous.length > 0" class="note">Peut-être seulement en version préconçue, à vérifier sur place : {{ names(ambiguous) }}</p>

    <Teleport to="body">
      <LinkViewer v-if="page" :url="page.url" :label="page.label" @close="page = null" />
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
.actions { display: flex; flex-wrap: wrap; gap: 0.3rem 0.75rem; margin-left: auto; }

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
