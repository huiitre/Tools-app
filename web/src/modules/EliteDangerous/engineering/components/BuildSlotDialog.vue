<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { fetchSlotModules } from '../fetch/outfitting.fetch'
import { displayName } from '@/modules/EliteDangerous/shared/utils/displayName'
import { useEngineeringPlanStore } from '../store/engineeringPlan.store'
import type { Blueprint } from '../types/engineering.types'
import type { BuildEngineering, BuildSlot, FittedModule } from '../types/outfitting.types'
import { slotLabel } from '../utils/engineeringLabels'
import { moduleFamilies, moduleVariant } from '../utils/shipBuild'
import { formatNumber } from '../utils/shipStatistics'
import BlueprintOptions from './BlueprintOptions.vue'
import DialogFrame from './DialogFrame.vue'

// Module d'un emplacement et son amélioration ; rien n'est changé avant « Appliquer ».
const props = defineProps<{ ship: string; slotInfo: BuildSlot }>()
const emit = defineEmits<{ apply: [module: string | null, engineering: BuildEngineering | null]; close: [] }>()

const store = useEngineeringPlanStore()
const modules = ref<FittedModule[] | null>(null)
const failed = ref(false)
const search = ref('')
const module = ref<FittedModule | null>(props.slotInfo.module)
const openFamily = ref<string | null>(props.slotInfo.module ? displayName(props.slotInfo.module) : null)
const engineering = ref<BuildEngineering | null>(props.slotInfo.module?.engineering ?? null)

const families = computed(() => moduleFamilies(modules.value ?? [], search.value))
const target = computed(() => module.value?.target ?? null)
const blueprints = computed(() => target.value ? store.blueprintsFor(target.value, false) : [])
const experimentals = computed(() => target.value ? store.blueprintsFor(target.value, true) : [])
const blueprint = computed(() => blueprints.value.find(candidate => candidate.name === engineering.value?.blueprint) ?? null)
const grades = computed(() => (blueprint.value?.grades ?? []).flatMap(entry => entry.grade === null ? [] : [entry.grade]))
const effects = computed(() => blueprint.value?.grades.find(entry => entry.grade === engineering.value?.grade)?.effects ?? [])
// Un module principal se remplace, il ne s'enlève pas.
const removable = computed(() => props.slotInfo.module !== null && props.slotInfo.category !== 'standard')

// L'amélioration est gardée si le nouveau module prend les mêmes plans, sans les valeurs relevées sur l'ancien.
function choose(candidate: FittedModule) {
  const keeps = engineering.value !== null && candidate.target !== null && candidate.target === module.value?.target
  if (candidate.key !== module.value?.key) {
    engineering.value = keeps ? { ...engineering.value!, modifiers: null } : null
  }
  module.value = candidate
}

function plan(change: Partial<BuildEngineering>) {
  const next = { blueprint: null, grade: 0, experimental: null, ...engineering.value, ...change, modifiers: null }
  engineering.value = next.blueprint || next.experimental ? next : null
}

function chooseBlueprint(candidate: Blueprint | null) {
  const highest = Math.max(0, ...(candidate?.grades ?? []).map(entry => entry.grade ?? 0))
  plan({ blueprint: candidate?.name ?? null, grade: highest })
}

async function load() {
  failed.value = false
  try {
    modules.value = (await fetchSlotModules(props.ship, props.slotInfo.slot)).data
  } catch {
    failed.value = true
  }
}

watch(search, () => {
  if (families.value.length === 1) openFamily.value = families.value[0].name
})

onMounted(load)
</script>

<template>
  <DialogFrame
    :label="`Équiper ${slotLabel(slotInfo.slot)}`"
    :eyebrow="`${slotLabel(slotInfo.slot)} · taille ${slotInfo.size}`"
    :title="module ? `${displayName(module)} ${moduleVariant(module)}` : 'Vide'"
    fixed-height
    @close="emit('close')"
  >
    <div class="layout">
      <div class="modules" :aria-busy="modules === null && !failed">
        <input v-model="search" type="search" placeholder="Chercher un module" aria-label="Chercher un module">
        <p v-if="failed" class="muted">Modules impossibles à charger. <button type="button" class="option" @click="load">Réessayer</button></p>
        <p v-else-if="modules && families.length === 0" class="muted">Aucun module de ce nom.</p>
        <div v-for="family in families" :key="family.english ?? family.name" class="family">
          <button type="button" class="family-name" :aria-expanded="openFamily === family.name" @click="openFamily = openFamily === family.name ? null : family.name">
            <i class="mdi" :class="openFamily === family.name ? 'mdi-chevron-down' : 'mdi-chevron-right'" aria-hidden="true" />
            <span>{{ family.name }} <small v-if="family.english">{{ family.english }}</small></span>
          </button>
          <div v-if="openFamily === family.name" class="options">
            <button
              v-for="candidate in family.modules"
              :key="candidate.key"
              type="button"
              class="option"
              :class="{ active: candidate.key === module?.key }"
              :title="`${formatNumber(candidate.mass, 1)} t · ${formatNumber(candidate.power, 2)} MW · ${formatNumber(candidate.price)} CR`"
              @click="choose(candidate)"
            >
              {{ moduleVariant(candidate) }}
            </button>
          </div>
        </div>
      </div>

      <aside class="plans">
        <p v-if="module" class="muted figures">
          {{ formatNumber(module.mass, 1) }} t · {{ formatNumber(module.power, 2) }} MW · {{ formatNumber(module.price) }} CR
        </p>
        <p v-if="module?.preEngineered" class="muted">Déjà amélioré d'usine.</p>
        <p v-else-if="module && !target" class="muted">Aucun plan d'ingénieur pour ce module.</p>
        <p v-if="engineering?.modifiers" class="muted">Amélioration relevée sur ton vaisseau.</p>

        <template v-if="target">
          <BlueprintOptions
            title="Plan"
            :blueprints="blueprints"
            :selected="engineering?.blueprint ?? null"
            clearable
            @select="chooseBlueprint"
          />
          <section v-if="grades.length">
            <h5>Grade</h5>
            <div class="options">
              <button
                v-for="grade in grades"
                :key="grade"
                type="button"
                class="option"
                :class="[`g${grade}`, { active: engineering?.grade === grade }]"
                @click="plan({ grade })"
              >
                <span class="grade">G{{ grade }}</span>
              </button>
            </div>
            <ul class="effects">
              <li v-for="effect in effects" :key="effect.property"><span>{{ effect.property }}</span><span :class="effect.isGood ? 'ready' : 'lacking'">{{ effect.value }}</span></li>
            </ul>
          </section>
          <BlueprintOptions
            v-if="experimentals.length"
            title="Expérimental"
            :blueprints="experimentals"
            :selected="engineering?.experimental ?? null"
            clearable
            @select="plan({ experimental: $event?.name ?? null })"
          />
        </template>
      </aside>
    </div>

    <template #footer>
      <button v-if="removable" type="button" class="option" @click="emit('apply', null, null)">Vider l'emplacement</button>
      <span class="spacer" />
      <button type="button" class="option" @click="emit('close')">Annuler</button>
      <button type="button" class="option active" :disabled="!module" @click="emit('apply', module!.key, engineering)">Appliquer</button>
    </template>
  </DialogFrame>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

.muted { margin: 0; color: var(--pico-muted-color); font-size: 0.78rem; }

.layout {
  display: grid;
  grid-template-columns: minmax(0, 1fr) minmax(0, 1.1fr);
  flex: 1;
  min-height: 0;

  @media (max-width: 760px) { grid-template-columns: 1fr; overflow-y: auto; }
}

.modules, .plans { padding: 0.8rem 1rem; overflow-y: auto; }
.plans { display: flex; flex-direction: column; gap: 0.9rem; border-left: 1px solid var(--pico-muted-border-color); }
.modules input { height: 1.9rem; margin: 0 0 0.5rem; padding-block: 0.2rem; font-size: 0.82rem; }

.family { border-top: 1px solid var(--pico-muted-border-color); }
.family .options { padding: 0 0 0.6rem 1.3rem; }

.family-name {
  display: flex;
  gap: 0.35rem;
  width: 100%;
  margin: 0;
  padding: 0.35rem 0;
  color: var(--pico-color);
  font-size: 0.82rem;
  font-weight: 400;
  text-align: left;
  background: none;
  border: none;
  box-shadow: none;

  .mdi, small { color: var(--pico-muted-color); }
  small { font-size: 0.72rem; }
}

.effects { margin: 0.6rem 0 0; padding: 0; }

.effects li {
  display: flex;
  justify-content: space-between;
  gap: 0.5rem;
  margin: 0;
  padding: 0.1rem 0;
  font-size: 0.78rem;
  list-style: none;
}

.spacer { flex: 1; }
</style>
