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
import { EQUIPMENT_GROUPS, slotLabel } from '../utils/engineeringLabels'
import { shipToBuy } from '../utils/moduleSellers'
import { modulesOf, moduleVariant, ownedShipLabel, sameModules, withSlot } from '../utils/shipBuild'
import BuildSlotDialog from './BuildSlotDialog.vue'
import ModuleRow from './ModuleRow.vue'
import NewModulesBlock from './NewModulesBlock.vue'
import StatisticsBlock from './StatisticsBlock.vue'
import { errorMessage } from '@/services/errorMessage'

// Compose un vaisseau : chaque changement de module ou d'amélioration refait la fiche.
// build null : vaisseau neuf, ou vaisseau possédé s'il y a une source ; rien n'y est enregistré, sauf en projet.
// source : vaisseau possédé modifié ici, ou dont le projet est la copie. wishedSlots : emplacements déjà dans la wishlist.
const props = defineProps<{
  ship: string
  build: ShipBuild | null
  source: FleetShip | null
  commanderFid: string
  canEdit: boolean
  wishedSlots?: string[]
}>()
const emit = defineEmits<{ created: [build: ShipBuild]; removed: [] }>()

const owned = props.build === null && props.source !== null
const store = useShipBuildsStore()
const sheet = ref<BuildSheet | null>(null)
const failed = ref(false)
const computing = ref(false)
const saving = ref(false)
const confirming = ref(false)
const selected = ref<BuildSlot | null>(null)
const newName = owned ? `${shipTypeLabel(props.ship)}, copie` : shipTypeLabel(props.ship)
const name = ref(props.build?.name ?? newName)
// Équipement enregistré, réel pour un vaisseau possédé, d'origine pour un vaisseau neuf : ce à quoi « Annuler » revient.
const reference = ref<BuildModule[]>([])
// Vaisseau auquel la fiche se compare : celui qui a été copié, tel qu'il est en jeu, sinon celui d'usine.
const baseline = ref<BuildSheet | null>(null)
// Le vaisseau s'achète avec ses modules s'il part d'un vaisseau d'usine.
const boughtShip = computed(() => props.build ? shipToBuy(props.build) : props.source ? null : props.ship)
const startLabel = computed(() => props.source ? `à ton ${ownedShipLabel(props.source)}` : 'au vaisseau d\'usine')

const groups = computed(() => EQUIPMENT_GROUPS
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
    if (request !== latestBaseline) return
    if (owned) followShip(data)
    baseline.value = data
  } catch (e) {
    if (request !== latestBaseline) return
    baseline.value = null
    if (owned && !sheet.value) failed.value = true
    console.warn('[EliteEngineering] Vaisseau de comparaison indisponible', e)
  }
}

// Vaisseau possédé relu : il remplace ce qui est affiché, sauf une modification en cours.
function followShip(real: BuildSheet) {
  const untouched = !sheet.value || sameModules(modulesOf(sheet.value), reference.value)
  reference.value = modulesOf(real)
  if (untouched) sheet.value = real
}

// Module changé en jeu sur le vaisseau de départ : les écarts suivent.
watch(() => `${props.source?.shipId} ${props.source?.at}`, loadBaseline, { immediate: true })

function apply(module: string | null, engineering: BuildEngineering | null) {
  if (!sheet.value || !selected.value) return
  const modules = withSlot(modulesOf(sheet.value), selected.value.slot, module, engineering)
  selected.value = null
  void evaluate(modules)
}

async function cancel() {
  if (owned && baseline.value) {
    latest++
    computing.value = false
    sheet.value = baseline.value
    return
  }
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
    const created = await store.add({ commanderFid: props.commanderFid, name: name.value.trim(), ship: props.ship, sourceShipId: props.source?.shipId ?? null, modules })
    toast.success(owned ? 'Copié en projet' : 'Projet créé')
    emit('created', created)
    // Le vaisseau revient à son équipement de départ pour la prochaine fois.
    name.value = newName
    void cancel()
  }, 'Erreur lors de l\'enregistrement du projet')
}

async function remove() {
  await run(async () => {
    await store.remove(props.build!.id)
    emit('removed')
  }, 'Erreur lors de la suppression du projet')
}

// Qualité du grade posé en jeu ; une amélioration voulue est toujours complète.
function quality(slot: BuildSlot): number {
  const real = owned ? props.source!.modules?.find(module => module.slot === slot.slot) : undefined
  const wanted = slot.module?.engineering
  return real?.engineering && real.blueprint === wanted?.blueprint && real.engineering.level === wanted?.grade ? real.engineering.quality : 1
}

// Un vaisseau possédé est déjà lu comme vaisseau de comparaison.
onMounted(() => { if (!owned) void load() })

const ready = computed(() => sheet.value !== null)
defineExpose({ ready, changed, computing, saving, save })
</script>

<template>
  <StatisticsBlock v-if="sheet || !failed" class="summary" :statistics="sheet?.statistics ?? null" :baseline="owned && !changed ? null : baseline?.statistics ?? null" :baseline-label="`Comparé ${startLabel}`" :busy="computing" />

  <slot v-if="!sheet && failed" name="unavailable">
    <section class="card empty">
      <strong>Vaisseau impossible à charger</strong>
      <small><button type="button" class="option" @click="load">Réessayer</button></small>
    </section>
  </slot>
  <section v-else-if="!sheet" class="card empty" aria-busy="true" />

  <template v-else>
    <section class="card module-groups">
      <div v-if="owned && changed" class="bar">
        <span class="unsaved">Modifications non enregistrées</span>
        <button type="button" class="option action" :disabled="saving" @click="cancel">
          <i class="mdi mdi-undo" aria-hidden="true" /> Annuler les modifications
        </button>
      </div>
      <form v-else-if="!owned" class="bar" @submit.prevent="save">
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
            :slot-size="slot.size"
            :name="slot.module ? displayName(slot.module) : null"
            :english-name="slot.module?.name ?? null"
            :size="slot.module ? moduleVariant(slot.module) : null"
            :target="slot.module?.target ?? null"
            :blueprint="slot.module?.engineering?.blueprint ?? null"
            :experimental="slot.module?.engineering?.experimental ?? null"
            :grade="slot.module?.engineering?.blueprint ? slot.module.engineering.grade : null"
            :quality="quality(slot)"
            :wished="wishedSlots?.includes(slot.slot)"
            :disabled="!canEdit"
            @click="selected = slot"
          />
        </div>
      </div>
    </section>

    <NewModulesBlock v-if="baseline" :sheet="sheet" :start="baseline" :start-label="`par rapport ${startLabel}`" :unsaved="changed" :ship-to-buy="boughtShip" :project="build !== null" />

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

.unsaved { flex: 1; color: var(--pico-muted-color); font-size: 0.78rem; }
.ship-name { color: var(--pico-muted-color); font-size: 0.75rem; }
.problem { margin: 0 0 0.3rem; font-size: 0.78rem; }
</style>
