<script setup lang="ts">
import { computed, ref } from 'vue'
import { storeToRefs } from 'pinia'
import toast from '@/services/toast'
import { useEngineersStore } from '@/modules/EliteDangerous/commander/store/engineers.store'
import { displayName } from '@/modules/EliteDangerous/shared/utils/displayName'
import { useEngineeringPlanStore } from '../store/engineeringPlan.store'
import { useEngineeringViewStore } from '../store/engineeringView.store'
import type { CraftRecipe } from '../types/engineering.types'
import { CRAFT_KINDS, craftGradeLabel, craftGroup, craftName, isUnlocked, standingLabel } from '../utils/engineeringLabels'
import { errorMessage } from '@/services/errorMessage'

// Recettes hors modules de vaisseau, par catégorie : la quantité voulue de chacune va dans la wishlist.
const props = defineProps<{ commanderFid: string; canEdit: boolean }>()

const MAX_QUANTITY = 999
const store = useEngineeringPlanStore()
const { craftKind: kind } = storeToRefs(useEngineeringViewStore())
const engineers = useEngineersStore()
const search = ref('')
const saving = ref(false)

const groups = computed(() => {
  const words = search.value.trim().toLowerCase()
  const byName = new Map<string, CraftRecipe[]>()
  for (const recipe of store.crafts.filter(candidate => candidate.kind === kind.value && matches(candidate, words))) {
    const name = craftGroup(recipe)
    byName.set(name, [...(byName.get(name) ?? []), recipe])
  }
  return [...byName].map(([name, recipes]) => ({ name, recipes }))
})

// Cherche dans le nom de la recette, ses ingrédients (français et anglais) et ses ingénieurs.
function matches(recipe: CraftRecipe, words: string): boolean {
  if (words === '') return true
  const texts = [recipe.target, recipe.name, ...recipe.engineers, ...recipe.ingredients.flatMap(item => [item.name, item.nameFr ?? ''])]
  return texts.some(text => text.toLowerCase().includes(words))
}

const quantityOf = (recipe: CraftRecipe) => store.craftQuantity(props.commanderFid, recipe)
const wishedIn = (candidate: string) =>
  store.craftWishes.filter(wish => wish.commanderFid === props.commanderFid && wish.kind === candidate).length

const standingOf = (name: string) => engineers.engineers.find(engineer => engineer.name === name)

async function setQuantity(recipe: CraftRecipe, quantity: number) {
  saving.value = true
  try {
    await store.saveCraftWish(props.commanderFid, recipe, quantity)
  } catch (error) {
    toast.error(errorMessage(error, 'Erreur lors de l\'enregistrement de la recette'))
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div class="column">
    <div class="toolbar">
      <div class="options">
        <button
          v-for="entry in CRAFT_KINDS"
          :key="entry.kind"
          type="button"
          class="option"
          :class="{ active: kind === entry.kind }"
          @click="kind = entry.kind"
        >
          {{ entry.label }}<b v-if="wishedIn(entry.kind) > 0" class="wished">{{ wishedIn(entry.kind) }}</b>
        </button>
      </div>
      <input v-model="search" type="search" placeholder="Recette, matériau, ingénieur…" aria-label="Rechercher une recette">
    </div>

    <section class="card">
      <p v-if="groups.length === 0" class="muted">Aucune recette trouvée.</p>
      <div v-for="group in groups" :key="group.name" class="group">
        <h4>{{ group.name }}</h4>
        <ul>
          <li v-for="recipe in group.recipes" :key="`${recipe.target}-${recipe.name}-${recipe.grade}`">
            <div class="body">
              <span>
                <span v-if="recipe.grade" class="grade" :class="`g${recipe.grade}`">{{ craftGradeLabel(recipe) }}</span>
                {{ craftName(recipe) }}
              </span>
              <small>
                <span v-for="item in recipe.ingredients" :key="item.symbol" class="ingredient" :title="item.name">
                  <b>{{ item.count }}</b> {{ displayName(item) }}
                </span>
              </small>
              <small v-if="recipe.effects.length > 0" class="effects">
                {{ recipe.effects.map(effect => `${effect.property} ${effect.value}`).join(' · ') }}
              </small>
              <small v-if="recipe.engineers.length > 0">
                <span
                  v-for="name in recipe.engineers"
                  :key="name"
                  class="ingredient"
                  :class="{ ready: isUnlocked(standingOf(name)) }"
                >
                  <i class="mdi" :class="isUnlocked(standingOf(name)) ? 'mdi-check' : 'mdi-lock-outline'" aria-hidden="true" />
                  {{ name }}<template v-if="!isUnlocked(standingOf(name))"> · {{ standingLabel(standingOf(name)).toLowerCase() }}</template>
                </span>
              </small>
            </div>
            <div v-if="canEdit" class="stepper" :class="{ on: quantityOf(recipe) > 0 }">
              <button
                type="button"
                class="icon-button"
                :aria-label="`Une de moins : ${craftName(recipe)}`"
                :disabled="saving || quantityOf(recipe) === 0"
                @click="setQuantity(recipe, quantityOf(recipe) - 1)"
              >
                <i class="mdi mdi-minus" aria-hidden="true" />
              </button>
              <span>{{ quantityOf(recipe) }}</span>
              <button
                type="button"
                class="icon-button"
                :aria-label="`Une de plus : ${craftName(recipe)}`"
                :disabled="saving || quantityOf(recipe) >= MAX_QUANTITY"
                @click="setQuantity(recipe, quantityOf(recipe) + 1)"
              >
                <i class="mdi mdi-plus" aria-hidden="true" />
              </button>
            </div>
          </li>
        </ul>
      </div>
    </section>
  </div>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

.column { display: grid; gap: 0.75rem; min-width: 0; }
.toolbar { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: 0.5rem 1rem; }

input[type='search'] {
  width: 16rem;
  height: 2rem;
  margin: 0;
  padding-block: 0;
  font-size: 0.8rem;
}

.group + .group { margin-top: 1rem; }
ul { margin: 0; padding: 0; }

li {
  display: flex;
  align-items: center;
  gap: 1rem;
  margin: 0;
  padding: 0.4rem 0;
  font-size: 0.83rem;
  list-style: none;
  border-top: 1px solid var(--pico-muted-border-color);
}

.body { display: flex; flex: 1; flex-direction: column; min-width: 0; line-height: 1.5; }
small { color: var(--pico-muted-color); font-size: 0.75rem; }
.ingredient { display: inline-block; margin-right: 0.8rem; }
.ingredient b { color: var(--pico-color); font-weight: 600; }
.wished { margin-left: 0.35rem; color: #f5a623; }

.stepper {
  display: grid;
  grid-template-columns: auto 1.8rem auto;
  align-items: center;
  color: var(--pico-muted-color);
  text-align: center;
  font-variant-numeric: tabular-nums;

  &.on span { color: #f5a623; font-weight: 600; }
}
</style>
