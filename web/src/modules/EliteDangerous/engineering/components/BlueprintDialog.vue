<script setup lang="ts">
import { computed, ref } from 'vue'
import toast from '@/services/toast'
import { useEngineersStore } from '@/modules/EliteDangerous/commander/store/engineers.store'
import { displayName } from '@/modules/EliteDangerous/shared/utils/displayName'
import type { FleetModule } from '@/modules/EliteDangerous/ship/types/ship.types'
import { fetchAutomaticRolls } from '../fetch/engineering.fetch'
import { useEngineeringPlanStore } from '../store/engineeringPlan.store'
import type { Blueprint, WishlistLine } from '../types/engineering.types'
import { improvementLabel, isUnlocked, moduleLabel, moduleTypeLabel, slotLabel, standingLabel } from '../utils/engineeringLabels'
import { defaultRolls, draftIngredients } from '../utils/wishlistDraft'
import BlueprintOptions from './BlueprintOptions.vue'
import DialogFrame from './DialogFrame.vue'
import GradeLevel from './GradeLevel.vue'
import { errorMessage } from '@/services/errorMessage'

// Plan, essais par grade et expérimental d'une ligne de la wishlist.
// wholeWishlist : ligne ouverte depuis la liste de courses complète, où le rang monté par une ligne sert aux suivantes.
const props = defineProps<{ module: FleetModule; line: WishlistLine; wholeWishlist: boolean }>()
const emit = defineEmits<{ close: [] }>()

const MAX_ROLLS = 50
const store = useEngineeringPlanStore()
const target = computed(() => props.module.target ?? '')
const blueprints = computed(() => store.blueprintsFor(target.value, false))
const experimentals = computed(() => store.blueprintsFor(target.value, true))

const blueprint = ref<Blueprint | null>(blueprints.value.find(candidate => candidate.name === props.line.blueprint) ?? null)
const rolls = ref<number[]>(blueprint.value ? [...props.line.rolls] : [0, 0, 0, 0, 0])
const experimental = ref<Blueprint | null>(experimentals.value.find(candidate => candidate.name === props.line.experimental) ?? null)
const manual = ref(props.line.manualRolls)
const saving = ref(false)

// Grades voulus affichés tout de suite, puis essais selon le rang chez l'ingénieur ; un réglage plus récent l'emporte.
let latest = 0
async function setAutomatic(wanted: number[]) {
  const request = ++latest
  manual.value = false
  rolls.value = wanted
  if (!blueprint.value || wanted.every(count => count === 0)) return
  try {
    const { data } = await fetchAutomaticRolls(props.line.id, {
      blueprint: blueprint.value.name, rolls: wanted, experimental: experimental.value?.name ?? null, wholeWishlist: props.wholeWishlist,
    })
    if (request === latest) rolls.value = data
  } catch (error) {
    if (request === latest) toast.error(errorMessage(error, 'Erreur lors du calcul des essais'))
  }
}

function choose(candidate: Blueprint | null) {
  if (!candidate) return
  blueprint.value = candidate
  void setAutomatic(defaultRolls(candidate, props.module))
}

// Grade maximum voulu : les essais redeviennent automatiques jusqu'à lui.
function stopAt(grade: number) {
  if (blueprint.value) void setAutomatic(defaultRolls(blueprint.value, props.module, grade))
}

function step(grade: number, delta: number) {
  latest++
  manual.value = true
  const next = [...rolls.value]
  next[grade - 1] = Math.min(MAX_ROLLS, Math.max(0, next[grade - 1] + delta))
  rolls.value = next
}

const available = computed(() => new Set((blueprint.value?.grades ?? []).map(entry => entry.grade)))
// Grade déjà posé sur le module avec ce plan : affiché comme fait.
const doneUpTo = computed(() => {
  const engineering = props.module.engineering
  if (!engineering || props.module.blueprint !== blueprint.value?.name) return 0
  return engineering.quality >= 1 ? engineering.level : engineering.level - 1
})
const topGrade = computed(() =>
  [...(blueprint.value?.grades ?? [])].reverse().find(entry => entry.grade !== null && rolls.value[entry.grade - 1] > 0) ?? null)
const ingredients = computed(() => draftIngredients(blueprint.value, rolls.value, experimental.value))
const totalRolls = computed(() => rolls.value.reduce((sum, count) => sum + count, 0))
const standings = computed(() => new Map(useEngineersStore().engineers.map(standing => [standing.name, standing])))
const engineers = computed(() => [...(topGrade.value?.engineers ?? [])].sort((a, b) =>
  Number(isUnlocked(standings.value.get(b))) - Number(isUnlocked(standings.value.get(a)))))
const withBlueprint = computed(() => blueprint.value !== null && totalRolls.value > 0)
const canSave = computed(() => withBlueprint.value || experimental.value !== null)

async function save() {
  saving.value = true
  try {
    await store.updateLine(props.line.id, {
      blueprint: withBlueprint.value ? blueprint.value!.name : null,
      rolls: withBlueprint.value ? rolls.value : [0, 0, 0, 0, 0],
      manualRolls: withBlueprint.value && manual.value,
      experimental: experimental.value?.name ?? null,
    })
    toast.success('Ligne modifiée')
    emit('close')
  } catch (error) {
    toast.error(errorMessage(error, 'Erreur lors de l\'enregistrement dans la wishlist'))
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <DialogFrame
    :label="`Planifier ${moduleLabel(module)}`"
    :eyebrow="`${slotLabel(module.slot)} · ${moduleTypeLabel(target)}`"
    :title="moduleLabel(module)"
    @close="emit('close')"
  >
    <template #heading>
      <span v-if="module.engineering" class="current">
        {{ improvementLabel(store.blueprints, target, module.blueprint ?? module.engineering.blueprintName) }}
        <GradeLevel :level="module.engineering.level" :quality="module.engineering.quality" />
        <span v-if="module.experimental ?? module.engineering.experimentalEffect" class="experimental">+ {{ improvementLabel(store.blueprints, target, module.experimental ?? module.engineering.experimentalEffect ?? '') }}</span>
      </span>
      <span v-else class="current">Non amélioré</span>
    </template>

    <div class="layout">
      <div class="choices">
        <BlueprintOptions title="Plan" :blueprints="blueprints" :selected="blueprint?.name ?? null" @select="choose" />

        <section v-if="blueprint">
          <h5>Essais par grade · clique sur un grade pour t'y arrêter</h5>
          <div class="grades">
            <div
              v-for="grade in 5"
              :key="grade"
              class="grade-step"
              :class="[`g${grade}`, { off: !available.has(grade), on: rolls[grade - 1] > 0 }]"
            >
              <button
                type="button"
                class="grade-name"
                :disabled="!available.has(grade) || grade <= doneUpTo"
                :aria-pressed="topGrade?.grade === grade"
                :title="grade <= doneUpTo ? 'Grade déjà fait sur ce module' : `S'arrêter au grade ${grade}`"
                @click="stopAt(grade)"
              >
                G{{ grade }}
              </button>
              <template v-if="available.has(grade)">
                <span v-if="grade <= doneUpTo && rolls[grade - 1] === 0" class="done"><i class="mdi mdi-check" aria-hidden="true" /> fait</span>
                <div class="stepper">
                  <button type="button" :disabled="rolls[grade - 1] === 0" :aria-label="`Un essai de moins au grade ${grade}`" @click="step(grade, -1)">−</button>
                  <span class="value">{{ rolls[grade - 1] }}</span>
                  <button type="button" :disabled="rolls[grade - 1] === MAX_ROLLS" :aria-label="`Un essai de plus au grade ${grade}`" @click="step(grade, 1)">+</button>
                </div>
              </template>
              <span v-else class="done">—</span>
            </div>
          </div>
          <p class="muted rolls-mode">
            <template v-if="manual">
              Réglé à la main.
              <button type="button" class="link" :disabled="totalRolls === 0" @click="setAutomatic([...rolls])">Remettre en automatique</button>
            </template>
            <template v-else>Automatique : selon ton rang chez l'ingénieur.</template>
          </p>
        </section>

        <BlueprintOptions
          v-if="experimentals.length"
          title="Expérimental"
          :blueprints="experimentals"
          :selected="experimental?.name ?? null"
          clearable
          @select="experimental = $event"
        />
      </div>

      <aside class="summary">
        <section>
          <h5>Matériaux <small v-if="ingredients.length">{{ ingredients.length }}</small></h5>
          <p v-if="ingredients.length === 0" class="muted">Choisis un plan et des grades.</p>
          <ul v-else>
            <li v-for="ingredient in ingredients" :key="ingredient.symbol">
              <span v-if="ingredient.grade" class="grade" :class="`g${ingredient.grade}`">G{{ ingredient.grade }}</span>
              <span class="material-name">
                {{ displayName(ingredient) }}
                <small v-if="ingredient.nameFr">{{ ingredient.name }}</small>
              </span>
              <span>{{ ingredient.count }}</span>
            </li>
          </ul>
        </section>

        <section v-if="topGrade">
          <h5>Ingénieurs · grade {{ topGrade.grade }}</h5>
          <ul>
            <li v-for="name in engineers" :key="name">
              <span>{{ name }}</span>
              <span :class="isUnlocked(standings.get(name)) ? 'ready' : 'muted'">{{ standingLabel(standings.get(name)) }}</span>
            </li>
          </ul>
        </section>

        <section v-if="topGrade?.effects.length || experimental">
          <h5>Effets</h5>
          <ul>
            <li v-for="effect in topGrade?.effects ?? []" :key="`b-${effect.property}`">
              <span>{{ effect.property }}</span><span :class="effect.isGood ? 'good' : 'bad'">{{ effect.value }}</span>
            </li>
            <li v-for="effect in experimental?.grades[0]?.effects ?? []" :key="`e-${effect.property}`">
              <span>{{ effect.property }}</span><span :class="effect.isGood ? 'good' : 'bad'">{{ effect.value }}</span>
            </li>
          </ul>
        </section>
      </aside>
    </div>

    <template #footer>
      <small class="muted total">
        <template v-if="withBlueprint">{{ totalRolls }} essai{{ totalRolls > 1 ? 's' : '' }}</template>
        <template v-if="withBlueprint && experimental"> + </template>
        <template v-if="experimental">1 expérimental</template>
      </small>
      <button type="button" class="secondary outline action" @click="emit('close')">Annuler</button>
      <button type="button" class="action" :disabled="!canSave || saving" :aria-busy="saving" @click="save">
        {{ line ? 'Enregistrer' : 'Ajouter à la wishlist' }}
      </button>
    </template>
  </DialogFrame>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

.current { display: flex; flex-wrap: wrap; gap: 0.4rem; color: var(--pico-muted-color); font-size: 0.75rem; }
.muted { color: var(--pico-muted-color); }

.layout {
  display: grid;
  grid-template-columns: minmax(0, 1.4fr) minmax(14rem, 1fr);
  flex: 1;
  min-height: 0;

  @media (max-width: 760px) { grid-template-columns: 1fr; overflow-y: auto; }
}

.choices, .summary { display: flex; flex-direction: column; gap: 1rem; padding: 0.9rem 1rem; overflow-y: auto; }
.summary { border-left: 1px solid var(--pico-muted-border-color); }

.grades { display: grid; grid-template-columns: repeat(5, minmax(0, 1fr)); gap: 0.3rem; }

.grade-step {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 0.15rem;
  padding: 0.35rem 0.2rem;
  color: var(--pico-muted-color);
  border: 1px solid var(--pico-muted-border-color);
  border-radius: var(--pico-border-radius);

  &.on { color: var(--pico-color); border-color: color-mix(in srgb, var(--grade-color) 55%, transparent); }
  &.off { opacity: 0.4; }
}

.grade-name {
  width: 100%;
  margin: 0;
  padding: 0.1rem 0;
  color: var(--grade-color);
  font-size: 0.75rem;
  font-weight: 600;
  background: none;
  border: none;
  box-shadow: none;

  &:hover:not(:disabled) { text-decoration: underline; }
  &:disabled { opacity: 1; cursor: default; }
}
.done { font-size: 0.75rem; }

.rolls-mode {
  margin: 0.4rem 0 0;
  font-size: 0.75rem;

  .link { width: auto; margin: 0; padding: 0; color: var(--pico-primary); font-size: inherit; background: none; border: none; box-shadow: none; }
  .link:hover:not(:disabled) { text-decoration: underline; }
}

.stepper {
  display: flex;
  align-items: center;

  button {
    width: 1.4rem;
    height: 1.4rem;
    margin: 0;
    padding: 0;
    color: var(--pico-muted-color);
    font-size: 0.95rem;
    line-height: 1;
    background: none;
    border: none;
    box-shadow: none;

    &:hover:not(:disabled) { color: var(--pico-color); }
    &:disabled { opacity: 0.35; }
  }

  .value { min-width: 1.5rem; text-align: center; font-variant-numeric: tabular-nums; }
}

.summary ul { margin: 0; padding: 0; }

.summary li {
  display: flex;
  align-items: baseline;
  justify-content: space-between;
  gap: 0.5rem;
  margin: 0;
  padding: 0.2rem 0;
  font-variant-numeric: tabular-nums;
  list-style: none;
}

.material-name { flex: 1; min-width: 0; }
.material-name small { color: var(--pico-muted-color); font-size: 0.72rem; }
.good { color: #3fb950; }
.bad { color: #e5484d; }

.total { flex: 1; }
.action { width: auto; margin: 0; padding: 0.3rem 0.8rem; font-size: 0.82rem; }
</style>
