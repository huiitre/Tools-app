<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref } from 'vue'
import toast from '@/services/toast'
import { useEngineeringPlanStore } from '../store/engineeringPlan.store'
import type { Blueprint, EngineerStanding, FleetModule, WishlistLine } from '../types/engineering.types'
import { moduleLabel, slotLabel, standingLabel } from '../utils/engineeringLabels'
import { defaultRolls, draftIngredients } from '../utils/wishlistDraft'
import GradeLevel from './GradeLevel.vue'

// Choix d'un plan, des essais par grade et d'un expérimental pour un module : ajout à la wishlist, ou modification de `line`.
const props = defineProps<{
  module: FleetModule
  shipId: number | null
  commanderFid: string
  engineers: EngineerStanding[]
  line: WishlistLine | null
}>()
const emit = defineEmits<{ close: [] }>()

const MAX_ROLLS = 50
const store = useEngineeringPlanStore()
const target = computed(() => props.module.target ?? '')
const blueprints = computed(() => store.blueprintsFor(target.value, false))
const experimentals = computed(() => store.blueprintsFor(target.value, true))

const initialBlueprint = props.line ? props.line.blueprint : props.module.blueprint
const blueprint = ref<Blueprint | null>(blueprints.value.find(candidate => candidate.name === initialBlueprint) ?? null)
const rolls = ref<number[]>(initialRolls())
const experimental = ref<Blueprint | null>(experimentals.value.find(candidate => candidate.name === props.line?.experimental) ?? null)
const saving = ref(false)

function initialRolls(): number[] {
  if (!blueprint.value) return [0, 0, 0, 0, 0]
  return props.line ? [...props.line.rolls] : defaultRolls(blueprint.value, props.module)
}

function choose(candidate: Blueprint) {
  blueprint.value = candidate
  rolls.value = defaultRolls(candidate, props.module)
}

// Grade maximum voulu : les essais repartent des valeurs proposées jusqu'à lui.
function stopAt(grade: number) {
  if (blueprint.value) rolls.value = defaultRolls(blueprint.value, props.module, grade)
}

function step(grade: number, delta: number) {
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
const standings = computed(() => new Map(props.engineers.map(standing => [standing.name, standing])))
const engineers = computed(() => [...(topGrade.value?.engineers ?? [])].sort((a, b) =>
  Number(standings.value.get(b)?.progress === 'Unlocked') - Number(standings.value.get(a)?.progress === 'Unlocked')))
const withBlueprint = computed(() => blueprint.value !== null && totalRolls.value > 0)
const canSave = computed(() => withBlueprint.value || experimental.value !== null)

async function save() {
  saving.value = true
  try {
    const change = {
      blueprint: withBlueprint.value ? blueprint.value!.name : null,
      rolls: withBlueprint.value ? rolls.value : [0, 0, 0, 0, 0],
      experimental: experimental.value?.name ?? null,
    }
    if (props.line) {
      await store.updateLine(props.line.id, change)
    } else {
      await store.addLine({
        commanderFid: props.commanderFid,
        shipId: props.shipId,
        slot: props.module.slot,
        module: props.module.item,
        target: target.value,
        ...change,
      })
    }
    toast.success(props.line ? 'Ligne modifiée' : 'Ajouté à la wishlist')
    emit('close')
  } catch (error: any) {
    toast.error(error?.response?.data?.message ?? 'Erreur lors de l\'enregistrement dans la wishlist')
  } finally {
    saving.value = false
  }
}

const onKey = (event: KeyboardEvent) => { if (event.key === 'Escape') emit('close') }
onMounted(() => window.addEventListener('keydown', onKey))
onBeforeUnmount(() => window.removeEventListener('keydown', onKey))
</script>

<template>
  <Teleport to="body">
    <div class="overlay" @click.self="emit('close')">
      <section class="dialog" role="dialog" aria-modal="true" :aria-label="`Planifier ${moduleLabel(module)}`">
        <header>
          <div class="heading">
            <span class="eyebrow">{{ slotLabel(module.slot) }} · {{ target }}</span>
            <h3>{{ moduleLabel(module) }}</h3>
            <span v-if="module.engineering" class="current">
              {{ module.blueprint ?? module.engineering.blueprintName }}
              <GradeLevel :level="module.engineering.level" :quality="module.engineering.quality" />
              <span v-if="module.experimental ?? module.engineering.experimentalEffect" class="experimental">+ {{ module.experimental ?? module.engineering.experimentalEffect }}</span>
            </span>
            <span v-else class="current">Non amélioré</span>
          </div>
          <button type="button" class="icon-button" title="Fermer" @click="emit('close')"><i class="mdi mdi-close" aria-hidden="true" /></button>
        </header>

        <div class="layout">
          <div class="choices">
            <section>
              <h5>Plan</h5>
              <div class="options">
                <button
                  v-for="candidate in blueprints"
                  :key="candidate.name"
                  type="button"
                  class="option"
                  :class="{ active: blueprint?.name === candidate.name }"
                  @click="choose(candidate)"
                >
                  {{ candidate.name }}
                </button>
              </div>
            </section>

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
            </section>

            <section v-if="experimentals.length">
              <h5>Expérimental</h5>
              <div class="options">
                <button type="button" class="option" :class="{ active: experimental === null }" @click="experimental = null">Aucun</button>
                <button
                  v-for="candidate in experimentals"
                  :key="candidate.name"
                  type="button"
                  class="option"
                  :class="{ active: experimental?.name === candidate.name }"
                  @click="experimental = candidate"
                >
                  {{ candidate.name }}
                </button>
              </div>
            </section>
          </div>

          <aside class="summary">
            <section>
              <h5>Matériaux <small v-if="ingredients.length">{{ ingredients.length }}</small></h5>
              <p v-if="ingredients.length === 0" class="muted">Choisis un plan et des grades.</p>
              <ul v-else>
                <li v-for="ingredient in ingredients" :key="ingredient.symbol">
                  <span v-if="ingredient.grade" class="grade" :class="`g${ingredient.grade}`">G{{ ingredient.grade }}</span>
                  <span class="material-name">
                    {{ ingredient.nameFr ?? ingredient.name }}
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
                  <span :class="standings.get(name)?.progress === 'Unlocked' ? 'ready' : 'muted'">{{ standingLabel(standings.get(name)) }}</span>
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

        <footer>
          <small class="muted">
            <template v-if="withBlueprint">{{ totalRolls }} essai{{ totalRolls > 1 ? 's' : '' }}</template>
            <template v-if="withBlueprint && experimental"> + </template>
            <template v-if="experimental">1 expérimental</template>
          </small>
          <button type="button" class="secondary outline" @click="emit('close')">Annuler</button>
          <button type="button" :disabled="!canSave || saving" :aria-busy="saving" @click="save">
            {{ line ? 'Enregistrer' : 'Ajouter à la wishlist' }}
          </button>
        </footer>
      </section>
    </div>
  </Teleport>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

.overlay {
  position: fixed;
  inset: 0;
  z-index: 1000;
  display: grid;
  place-items: center;
  padding: 1rem;
  background: rgb(0 0 0 / 60%);
}

.dialog {
  display: flex;
  flex-direction: column;
  width: min(820px, 100%);
  max-height: 90vh;
  overflow: hidden;
  font-size: 0.82rem;
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-muted-border-color);
  border-radius: var(--pico-border-radius);
}

header {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 1rem;
  padding: 0.8rem 1rem;
  border-bottom: 1px solid var(--pico-muted-border-color);
}

.heading { display: flex; flex-direction: column; min-width: 0; line-height: 1.45; }
.eyebrow, .current { color: var(--pico-muted-color); font-size: 0.75rem; }
.current { display: flex; flex-wrap: wrap; gap: 0.4rem; }
h3 { margin: 0; font-size: 1rem; font-weight: 600; }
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

h5 {
  margin: 0 0 0.35rem;
  color: var(--pico-muted-color);
  font-size: 0.75rem;
  font-weight: 400;
}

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

footer {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  padding: 0.6rem 1rem;
  border-top: 1px solid var(--pico-muted-border-color);

  small { flex: 1; }
  button { width: auto; margin: 0; padding: 0.3rem 0.8rem; font-size: 0.82rem; }
}
</style>
