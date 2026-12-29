<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import toast from '@/services/toast'
import { useUnsavedWork } from '@/modules/Core/AiTools/unsavedWork'
import { shipTypeLabel } from '@/modules/EliteDangerous/ship/utils/shipNames'
import { evaluateBuild, fetchFleetShip, fetchStockShip } from '../fetch/outfitting.fetch'
import { useShipBuildsStore } from '../store/shipBuilds.store'
import { displayName } from '@/modules/EliteDangerous/shared/utils/displayName'
import type { FleetShip } from '@/modules/EliteDangerous/ship/types/ship.types'
import type { BuildEngineering, BuildModule, BuildSheet, BuildSlot, ShipBuild } from '../types/outfitting.types'
import { MODULE_GROUPS, slotLabel } from '../utils/engineeringLabels'
import { modulesOf, moduleVariant, ownedShipLabel, sameModules, withSlot } from '../utils/shipBuild'
import BuildSlotDialog from './BuildSlotDialog.vue'
import ModuleRow from './ModuleRow.vue'
import NewModulesBlock from './NewModulesBlock.vue'
import StatisticsBlock from './StatisticsBlock.vue'
import { errorMessage } from '@/services/errorMessage'

// Compose un vaisseau : chaque changement de module ou d'amélioration refait la fiche.
// build null : vaisseau neuf, à enregistrer en projet. source : vaisseau possédé dont le projet est la copie.
const props = defineProps<{ ship: string; build: ShipBuild | null; source: FleetShip | null; commanderFid: string; canEdit: boolean }>()
const emit = defineEmits<{ created: [build: ShipBuild]; removed: [] }>()

const store = useShipBuildsStore()
const sheet = ref<BuildSheet | null>(null)
const failed = ref(false)
const computing = ref(false)
const saving = ref(false)
const confirming = ref(false)
const selected = ref<BuildSlot | null>(null)
const name = ref(props.build?.name ?? shipTypeLabel(props.ship))
// Équipement enregistré, ou d'origine pour un vaisseau neuf : ce à quoi « Annuler » revient.
const reference = ref<BuildModule[]>([])
// Vaisseau auquel la fiche se compare : celui qui a été copié, tel qu'il est en jeu, sinon celui d'usine.
const baseline = ref<BuildSheet | null>(null)
const startLabel = computed(() => props.source ? `à ton ${ownedShipLabel(props.source)}` : 'au vaisseau d\'usine')

const groups = computed(() => MODULE_GROUPS
  .map(group => ({ ...group, slots: (sheet.value?.slots ?? []).filter(slot => slot.category === group.category) }))
  .filter(group => group.slots.length > 0))
const changed = computed(() => sheet.value !== null
  && (!sameModules(modulesOf(sheet.value), reference.value) || (props.build !== null && name.value.trim() !== props.build.name)))

useUnsavedWork(() => changed.value ? `vaisseau « ${name.value} » modifié mais pas enregistré` : null)

// Projet modifié par un assistant IA : la fiche suit, sauf si une modification est en cours ici.
watch(() => props.build, (build, before) => {
  if (!build || !before || !sheet.value || saving.value) return
  if (!sameModules(modulesOf(sheet.value), reference.value) || name.value.trim() !== before.name) return
  name.value = build.name
  void load()
})

// L'API cite les emplacements par leur nom de jeu.
const problems = computed(() => (sheet.value?.problems ?? []).map(problem =>
  sheet.value!.slots.reduce((text, slot) => text.replace(new RegExp(`\\b${slot.slot}\\b`), slotLabel(slot.slot)), problem)))

// Une réponse dépassée par un changement plus récent est ignorée.
let latest = 0

async function evaluate(modules: BuildModule[]) {
  const request = ++latest
  computing.value = true
  try {
    const { data } = await evaluateBuild(props.ship, modules)
    if (request === latest) sheet.value = data
  } catch (error) {
    if (request === latest) toast.error(errorMessage(error, 'Erreur lors du calcul du vaisseau'))
  } finally {
    if (request === latest) computing.value = false
  }
}

async function load() {
  failed.value = false
  try {
    const { data } = props.build ? await evaluateBuild(props.ship, props.build.modules) : await fetchStockShip(props.ship)
    sheet.value = data
    reference.value = modulesOf(data)
  } catch {
    failed.value = true
  }
}

// Sans elle, la fiche s'affiche sans écart. Une réponse dépassée est ignorée.
let latestBaseline = 0

async function loadBaseline() {
  const request = ++latestBaseline
  try {
    const { data } = props.source ? await fetchFleetShip(props.commanderFid, props.source.shipId) : await fetchStockShip(props.ship)
    if (request === latestBaseline) baseline.value = data
  } catch (e) {
    if (request === latestBaseline) baseline.value = null
    console.warn('[EliteEngineering] Vaisseau de comparaison indisponible', e)
  }
}

// Module changé en jeu sur le vaisseau copié : les écarts suivent.
watch(() => `${props.source?.shipId} ${props.source?.at}`, loadBaseline, { immediate: true })

function apply(module: string | null, engineering: BuildEngineering | null) {
  if (!sheet.value || !selected.value) return
  const modules = withSlot(modulesOf(sheet.value), selected.value.slot, module, engineering)
  selected.value = null
  void evaluate(modules)
}

async function cancel() {
  if (props.build) name.value = props.build.name
  await evaluate(reference.value)
}

async function run(action: () => Promise<void>, failure: string) {
  saving.value = true
  try {
    await action()
  } catch (error) {
    toast.error(errorMessage(error, failure))
  } finally {
    saving.value = false
  }
}

async function save() {
  if (!sheet.value) return
  const modules = modulesOf(sheet.value)
  await run(async () => {
    if (props.build) {
      const saved = await store.update(props.build.id, name.value.trim(), modules)
      name.value = saved.name
      reference.value = modules
      toast.success('Projet et wishlist enregistrés')
      return
    }
    const created = await store.add({ commanderFid: props.commanderFid, name: name.value.trim(), ship: props.ship, sourceShipId: null, modules })
    toast.success('Projet créé')
    emit('created', created)
    // Le vaisseau neuf redevient d'origine pour la prochaine fois.
    name.value = shipTypeLabel(props.ship)
    void evaluate(reference.value)
  }, 'Erreur lors de l\'enregistrement du projet')
}

async function remove() {
  await run(async () => {
    await store.remove(props.build!.id)
    emit('removed')
  }, 'Erreur lors de la suppression du projet')
}

onMounted(load)
</script>

<template>
  <StatisticsBlock v-if="sheet || !failed" class="summary" :statistics="sheet?.statistics ?? null" :baseline="baseline?.statistics ?? null" :baseline-label="`Comparé ${startLabel}`" :busy="computing" />

  <section v-if="!sheet" class="card empty" :aria-busy="!failed">
    <template v-if="failed">
      <strong>Vaisseau impossible à charger</strong>
      <small><button type="button" class="option" @click="load">Réessayer</button></small>
    </template>
  </section>

  <template v-else>
    <section class="card module-groups">
      <form class="bar" @submit.prevent="save">
        <input v-if="canEdit" v-model="name" type="text" maxlength="100" aria-label="Nom du projet" required>
        <strong v-else>{{ name }}</strong>
        <span class="ship-name">{{ shipTypeLabel(ship) }}</span>
        <template v-if="canEdit">
          <button v-if="changed" type="button" class="option" :disabled="saving" @click="cancel">Annuler</button>
          <button v-if="!build || changed" type="submit" class="option active" :disabled="saving || computing || !name.trim()">
            {{ build ? 'Enregistrer' : 'Enregistrer en projet' }}
          </button>
          <template v-if="build">
            <button v-if="!confirming" type="button" class="icon-button" title="Supprimer le projet" @click="confirming = true">
              <i class="mdi mdi-delete-outline" aria-hidden="true" />
            </button>
            <template v-else>
              <button type="button" class="option lacking" :disabled="saving" title="Ses lignes de wishlist partent aussi" @click="remove">Supprimer</button>
              <button type="button" class="option" @click="confirming = false">Garder</button>
            </template>
          </template>
        </template>
      </form>
      <p v-for="problem in problems" :key="problem" class="problem warning"><i class="mdi mdi-alert-outline" aria-hidden="true" /> {{ problem }}</p>

      <div class="columns">
        <div v-for="group in groups" :key="group.category" class="group" :class="group.category">
          <h4><i class="mdi" :class="group.icon" aria-hidden="true" />{{ group.label }}</h4>
          <ModuleRow
            v-for="slot in group.slots"
            :key="slot.slot"
            :slot-name="slot.slot"
            :name="slot.module ? displayName(slot.module) : null"
            :english-name="slot.module?.name ?? null"
            :size="slot.module ? moduleVariant(slot.module) : null"
            :blueprint="slot.module?.engineering?.blueprint ?? null"
            :experimental="slot.module?.engineering?.experimental ?? null"
            :grade="slot.module?.engineering?.blueprint ? slot.module.engineering.grade : null"
            :quality="1"
            :disabled="!canEdit"
            @click="selected = slot"
          />
        </div>
      </div>
    </section>

    <NewModulesBlock v-if="baseline" :sheet="sheet" :start="baseline" :start-label="`par rapport ${startLabel}`" />

    <BuildSlotDialog v-if="selected" :ship="ship" :slot-info="selected" @apply="apply" @close="selected = null" />
  </template>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

.bar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.4rem;
  margin: 0 0 0.6rem;

  input {
    flex: 1 1 10rem;
    width: auto;
    height: 1.9rem;
    margin: 0;
    padding: 0.2rem 0.5rem;
    font-size: 0.85rem;
  }
}

.ship-name { color: var(--pico-muted-color); font-size: 0.75rem; }
.problem { margin: 0 0 0.3rem; font-size: 0.78rem; }
</style>
