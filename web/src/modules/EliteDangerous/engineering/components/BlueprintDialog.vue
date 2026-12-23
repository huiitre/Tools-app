<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref } from 'vue'
import toast from '@/services/toast'
import { useEngineeringPlanStore } from '../store/engineeringPlan.store'
import type { Blueprint, EngineerStanding, FleetModule } from '../types/engineering.types'
import { moduleLabel, slotLabel, standingLabel } from '../utils/engineeringLabels'
import { defaultRolls, draftIngredients } from '../utils/wishlistDraft'
import GradePips from './GradePips.vue'

// Choix d'un plan, des essais par grade et d'un expérimental pour un module, puis ajout à la wishlist.
const props = defineProps<{ module: FleetModule; shipId: number; commanderFid: string; engineers: EngineerStanding[] }>()
const emit = defineEmits<{ close: [] }>()

const MAX_ROLLS = 50
const store = useEngineeringPlanStore()
const target = computed(() => props.module.target ?? '')
const blueprints = computed(() => store.blueprintsFor(target.value, false))
const experimentals = computed(() => store.blueprintsFor(target.value, true))

const blueprint = ref<Blueprint | null>(blueprints.value.find(candidate => candidate.name === props.module.blueprint) ?? null)
const rolls = ref<number[]>(blueprint.value ? defaultRolls(blueprint.value, props.module) : [0, 0, 0, 0, 0])
const experimental = ref<Blueprint | null>(null)
const saving = ref(false)

function choose(candidate: Blueprint) {
  blueprint.value = candidate
  rolls.value = defaultRolls(candidate, props.module)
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
const canAdd = computed(() => withBlueprint.value || experimental.value !== null)

function standingTone(name: string): string {
  const progress = standings.value.get(name)?.progress
  if (progress === 'Unlocked') return 'ok'
  if (progress === 'Invited' || progress === 'Acquainted') return 'warn'
  if (progress === 'Barred') return 'bad'
  return ''
}

async function add() {
  saving.value = true
  try {
    await store.addLine({
      commanderFid: props.commanderFid,
      shipId: props.shipId,
      slot: props.module.slot,
      module: props.module.item,
      target: target.value,
      blueprint: withBlueprint.value ? blueprint.value!.name : null,
      rolls: withBlueprint.value ? rolls.value : [0, 0, 0, 0, 0],
      experimental: experimental.value?.name ?? null,
    })
    toast.success('Ajouté à la wishlist')
    emit('close')
  } catch (error: any) {
    toast.error(error?.response?.data?.message ?? 'Erreur lors de l\'ajout à la wishlist')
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
              <GradePips :level="module.engineering.level" :quality="module.engineering.quality" />
              <span v-if="module.experimental ?? module.engineering.experimentalEffect" class="tag experimental">
                <i class="mdi mdi-flask-outline" aria-hidden="true" />{{ module.experimental ?? module.engineering.experimentalEffect }}
              </span>
            </span>
            <span v-else class="current muted">Non amélioré</span>
          </div>
          <button type="button" class="icon" title="Fermer" @click="emit('close')"><i class="mdi mdi-close" aria-hidden="true" /></button>
        </header>

        <div class="layout">
          <div class="choices">
            <section>
              <h5>Plan</h5>
              <div class="chips">
                <button
                  v-for="candidate in blueprints"
                  :key="candidate.name"
                  type="button"
                  class="chip"
                  :class="{ active: blueprint?.name === candidate.name }"
                  @click="choose(candidate)"
                >
                  {{ candidate.name }}
                </button>
              </div>
            </section>

            <section v-if="blueprint">
              <h5>Essais par grade</h5>
              <div class="grades">
                <div
                  v-for="grade in 5"
                  :key="grade"
                  class="grade"
                  :class="[`g${grade}`, { off: !available.has(grade), on: rolls[grade - 1] > 0 }]"
                >
                  <span class="grade-name">G{{ grade }}</span>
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
              <div class="chips">
                <button type="button" class="chip" :class="{ active: experimental === null }" @click="experimental = null">Aucun</button>
                <button
                  v-for="candidate in experimentals"
                  :key="candidate.name"
                  type="button"
                  class="chip experimental"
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
              <ul v-else class="materials">
                <li v-for="ingredient in ingredients" :key="ingredient.symbol">
                  <span v-if="ingredient.grade" class="grade-badge" :class="`g${ingredient.grade}`">G{{ ingredient.grade }}</span>
                  <span class="material-name">
                    {{ ingredient.nameFr ?? ingredient.name }}
                    <small v-if="ingredient.nameFr">{{ ingredient.name }}</small>
                  </span>
                  <strong>×{{ ingredient.count }}</strong>
                </li>
              </ul>
            </section>

            <section v-if="topGrade">
              <h5>Ingénieurs · grade {{ topGrade.grade }}</h5>
              <ul class="engineers">
                <li v-for="name in engineers" :key="name">
                  <span>{{ name }}</span>
                  <span class="tag" :class="standingTone(name)">{{ standingLabel(standings.get(name)) }}</span>
                </li>
              </ul>
            </section>

            <section v-if="topGrade?.effects.length || experimental">
              <h5>Effets</h5>
              <div class="effects">
                <span v-for="effect in topGrade?.effects ?? []" :key="`b-${effect.property}`" class="effect" :class="effect.isGood ? 'good' : 'bad'">
                  {{ effect.property }} <strong>{{ effect.value }}</strong>
                </span>
                <span v-for="effect in experimental?.grades[0]?.effects ?? []" :key="`e-${effect.property}`" class="effect" :class="effect.isGood ? 'good' : 'bad'">
                  {{ effect.property }} <strong>{{ effect.value }}</strong>
                </span>
              </div>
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
          <button type="button" :disabled="!canAdd || saving" :aria-busy="saving" @click="add">
            <i class="mdi mdi-star-plus-outline" aria-hidden="true" /> Ajouter à la wishlist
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
  backdrop-filter: blur(4px);
}

.dialog {
  display: flex;
  flex-direction: column;
  width: min(980px, 100%);
  max-height: 90vh;
  font-size: 0.85rem;
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-muted-border-color);
  border-radius: 14px;
  box-shadow: 0 24px 70px rgb(0 0 0 / 50%);
  overflow: hidden;
}

header {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 1rem;
  padding: 1rem 1.25rem 0.9rem;
  border-bottom: 1px solid var(--pico-muted-border-color);
  background: linear-gradient(120deg, color-mix(in srgb, var(--pico-primary) 12%, transparent), transparent 60%);
}

.heading { display: flex; flex-direction: column; gap: 0.25rem; min-width: 0; }
.eyebrow { color: var(--pico-muted-color); font-size: 0.68rem; font-weight: 600; letter-spacing: 0.05em; text-transform: uppercase; }
h3 { margin: 0; font-size: 1.15rem; }
.current { display: flex; flex-wrap: wrap; align-items: center; gap: 0.5rem; font-size: 0.8rem; }
.muted { color: var(--pico-muted-color); }

.icon {
  flex: 0 0 auto;
  width: 2rem;
  height: 2rem;
  margin: 0;
  padding: 0;
  color: var(--pico-muted-color);
  font-size: 1.1rem;
  background: none;
  border: none;
  border-radius: 50%;
  box-shadow: none;

  &:hover { color: var(--pico-color); background: var(--pico-secondary-background); }
}

.layout {
  display: grid;
  grid-template-columns: minmax(0, 1.45fr) minmax(16rem, 1fr);
  flex: 1;
  min-height: 0;

  @media (max-width: 760px) { grid-template-columns: 1fr; overflow-y: auto; }
}

.choices, .summary {
  display: flex;
  flex-direction: column;
  gap: 1.1rem;
  padding: 1rem 1.25rem;
  overflow-y: auto;
}

.summary {
  border-left: 1px solid var(--pico-muted-border-color);
  background: color-mix(in srgb, var(--pico-background-color) 45%, transparent);
}

h5 {
  margin: 0 0 0.5rem;
  color: var(--pico-muted-color);
  font-size: 0.7rem;
  font-weight: 700;
  letter-spacing: 0.05em;
  text-transform: uppercase;

  small { margin-left: 0.25rem; font-weight: 500; }
}

.chips { display: flex; flex-wrap: wrap; gap: 0.35rem; }

.chip {
  width: auto;
  margin: 0;
  padding: 0.35rem 0.75rem;
  color: var(--pico-color);
  font-size: 0.78rem;
  font-weight: 500;
  background: transparent;
  border: 1px solid var(--pico-muted-border-color);
  border-radius: 999px;
  box-shadow: none;
  transition: border-color 0.15s, background 0.15s;

  &:hover { border-color: var(--pico-primary); }

  &.active {
    color: var(--pico-primary-inverse);
    background: var(--pico-primary);
    border-color: var(--pico-primary);
  }

  &.experimental.active { color: #fff; background: #c04fb2; border-color: #c04fb2; }
}

.grades { display: grid; grid-template-columns: repeat(5, minmax(0, 1fr)); gap: 0.4rem; }

.grade {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 0.35rem;
  padding: 0.55rem 0.3rem;
  border: 1px solid var(--pico-muted-border-color);
  border-top: 3px solid color-mix(in srgb, var(--grade-color) 35%, transparent);
  border-radius: 10px;
  transition: border-color 0.15s, background 0.15s;

  &.on {
    border-color: color-mix(in srgb, var(--grade-color) 60%, transparent);
    border-top-color: var(--grade-color);
    background: color-mix(in srgb, var(--grade-color) 9%, transparent);
  }

  &.off { opacity: 0.4; }
}

.grade-name { color: var(--grade-color); font-weight: 800; }
.done { color: var(--pico-muted-color); font-size: 0.7rem; }

.stepper {
  display: flex;
  align-items: center;
  gap: 0.15rem;

  button {
    width: 1.5rem;
    height: 1.5rem;
    margin: 0;
    padding: 0;
    color: var(--pico-color);
    font-size: 0.95rem;
    line-height: 1;
    background: var(--pico-secondary-background);
    border: none;
    border-radius: 6px;
    box-shadow: none;

    &:disabled { opacity: 0.35; }
  }

  .value { min-width: 1.6rem; font-weight: 700; text-align: center; font-variant-numeric: tabular-nums; }
}

.materials, .engineers { display: flex; flex-direction: column; gap: 0.15rem; margin: 0; padding: 0; }

.materials li, .engineers li {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  margin: 0;
  padding: 0.3rem 0;
  list-style: none;
  border-bottom: 1px solid color-mix(in srgb, var(--pico-muted-border-color) 60%, transparent);

  &:last-child { border-bottom: none; }
}

.engineers li { justify-content: space-between; }

.material-name {
  display: flex;
  flex: 1;
  flex-direction: column;
  min-width: 0;
  line-height: 1.2;

  small { color: var(--pico-muted-color); font-size: 0.68rem; }
}

.materials strong { font-variant-numeric: tabular-nums; }

.effects { display: flex; flex-wrap: wrap; gap: 0.3rem; }

.effect {
  padding: 0.15rem 0.5rem;
  font-size: 0.72rem;
  border-radius: 6px;

  &.good { color: #3fb950; background: color-mix(in srgb, #3fb950 12%, transparent); }
  &.bad { color: #e5484d; background: color-mix(in srgb, #e5484d 12%, transparent); }
}

footer {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  padding: 0.75rem 1.25rem;
  border-top: 1px solid var(--pico-muted-border-color);

  small { flex: 1; }
  button { width: auto; margin: 0; padding: 0.45rem 1rem; font-size: 0.85rem; }
}
</style>
