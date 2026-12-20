<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import type { Species } from '@/modules/EliteDangerous/exobiology/types/exobiology.types'
import { allSpecies, FIRST_LOGGED_BONUS_FACTOR } from '../utils/exobioKnowledge'
import { formatCredits } from '@/modules/EliteDangerous/shared/utils/formatCredits'

// Choix des plantes suivies : décochée, une espèce sort des listes et des totaux.
const props = defineProps<{
  open: boolean
  excluded: string[]
}>()

const emit = defineEmits<{
  apply: [excluded: string[]]
  close: []
}>()

type Sort = 'genus' | 'value'
// Tri gardé d'une ouverture à l'autre, comme le filtre.
const SORT_STORAGE_KEY = 'elite.speciesSort'
const sort = ref<Sort>(localStorage.getItem(SORT_STORAGE_KEY) === 'value' ? 'value' : 'genus')
watch(sort, value => localStorage.setItem(SORT_STORAGE_KEY, value))
const pending = ref<string[]>([])

// Échantillons thargoïdes exclus : ils ne sont jamais prédits.
const species = allSpecies().filter(item => !item.thargoid)

interface GenusGroup {
  genus: string
  species: Species[]
}

const groups = computed<GenusGroup[]>(() => {
  if (sort.value === 'value') {
    return [{ genus: '', species: [...species].sort((a, b) => b.value - a.value || a.name.localeCompare(b.name)) }]
  }
  const byGenus = new Map<string, Species[]>()
  for (const item of species) byGenus.set(item.genus, [...(byGenus.get(item.genus) ?? []), item])
  return [...byGenus.keys()].sort().map(genus => ({
    genus,
    species: (byGenus.get(genus) ?? []).sort((a, b) => b.value - a.value || a.name.localeCompare(b.name)),
  }))
})

const checkedCount = computed(() => species.length - pending.value.length)

function isChecked(item: Species): boolean {
  return !pending.value.includes(item.name)
}

function toggleSpecies(item: Species) {
  pending.value = isChecked(item) ? [...pending.value, item.name] : pending.value.filter(name => name !== item.name)
}

function genusState(group: GenusGroup): 'all' | 'some' | 'none' {
  const checked = group.species.filter(isChecked).length
  if (checked === group.species.length) return 'all'
  return checked === 0 ? 'none' : 'some'
}

function toggleGenus(group: GenusGroup) {
  const names = group.species.map(item => item.name)
  const others = pending.value.filter(name => !names.includes(name))
  pending.value = genusState(group) === 'all' ? [...others, ...names] : others
}

function bonusValue(item: Species): number {
  return item.value * (1 + FIRST_LOGGED_BONUS_FACTOR)
}

watch(() => props.open, isOpen => {
  if (isOpen) pending.value = [...props.excluded]
})
</script>

<template>
  <Teleport to="body">
    <Transition name="species-modal">
      <div v-if="open" class="species-modal-backdrop" @mousedown.self="emit('close')">
        <section class="species-modal" role="dialog" aria-modal="true" aria-label="Plantes suivies">
          <header class="species-modal__header">
            <div>
              <strong>Plantes suivies</strong>
              <small>Une plante décochée disparaît des listes et des montants estimés.</small>
            </div>
            <div class="species-modal__actions">
              <span>{{ checkedCount }}/{{ species.length }}</span>
              <button type="button" aria-label="Fermer" @click="emit('close')">
                <i class="mdi mdi-close" />
              </button>
            </div>
          </header>

          <div class="species-modal__toolbar">
            <div class="sort" role="tablist">
              <button type="button" :class="{ active: sort === 'genus' }" @click="sort = 'genus'">Par genre</button>
              <button type="button" :class="{ active: sort === 'value' }" @click="sort = 'value'">Par prix</button>
            </div>
            <div class="bulk">
              <button type="button" @click="pending = []">Tout cocher</button>
              <button type="button" @click="pending = species.map(item => item.name)">Tout décocher</button>
            </div>
          </div>

          <div class="species-modal__list custom-scrollbar">
            <div v-for="group in groups" :key="group.genus || 'all'" class="genus">
              <button v-if="group.genus" type="button" class="genus-header" @click="toggleGenus(group)">
                <i
                  class="mdi"
                  :class="{
                    'mdi-checkbox-marked': genusState(group) === 'all',
                    'mdi-minus-box': genusState(group) === 'some',
                    'mdi-checkbox-blank-outline': genusState(group) === 'none',
                  }"
                  aria-hidden="true"
                />
                <strong>{{ group.genus }}</strong>
                <small>{{ group.species.length }} espèce{{ group.species.length > 1 ? 's' : '' }}</small>
              </button>
              <button
                v-for="item in group.species"
                :key="item.name"
                type="button"
                class="species-option"
                :class="{ unchecked: !isChecked(item), nested: group.genus }"
                @click="toggleSpecies(item)"
              >
                <i class="mdi" :class="isChecked(item) ? 'mdi-checkbox-marked' : 'mdi-checkbox-blank-outline'" aria-hidden="true" />
                <span class="name">{{ item.name }}</span>
                <span class="value">{{ formatCredits(item.value) }}</span>
                <span class="bonus" title="Avec le bonus de première découverte">×5 <strong>{{ formatCredits(bonusValue(item)) }}</strong></span>
              </button>
            </div>
          </div>

          <footer>
            <button type="button" @click="emit('apply', pending)">Valider</button>
          </footer>
        </section>
      </div>
    </Transition>
  </Teleport>
</template>

<style scoped lang="scss">
.species-modal-backdrop {
  position: fixed;
  z-index: 1100;
  inset: 0;
  display: grid;
  place-items: center;
  padding: 1rem;
  background: rgb(0 0 0 / 58%);
  backdrop-filter: blur(3px);
}

.species-modal {
  display: flex;
  flex-direction: column;
  width: min(560px, 100%);
  max-height: min(720px, calc(100vh - 2rem));
  padding: 1rem;
  margin: 0;
  overflow: hidden;
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-muted-border-color);
  border-radius: 12px;
  box-shadow: 0 18px 50px rgb(0 0 0 / 42%);
}

.species-modal__header,
.species-modal__actions,
.species-modal__toolbar,
footer {
  display: flex;
  align-items: center;
}

.species-modal__header {
  justify-content: space-between;
  gap: 1rem;

  strong,
  small { display: block; }
  strong { font-size: .86rem; }
  small { margin-top: .2rem; color: var(--pico-muted-color); font-size: .66rem; }
}

.species-modal__actions { gap: .65rem; }
.species-modal__actions span { padding: .15rem .42rem; border-radius: 999px; background: color-mix(in srgb, var(--pico-primary) 16%, transparent); color: var(--pico-primary); font-size: .65rem; font-weight: 700; }
.species-modal__actions button { display: grid; place-items: center; width: 2rem; height: 2rem; margin: 0; padding: 0; border-color: var(--pico-muted-border-color); background: transparent; color: var(--pico-muted-color); }

.species-modal__toolbar { justify-content: space-between; margin-top: 1rem; gap: 1rem; }

.sort {
  display: inline-flex;
  padding: 2px;
  border: 1px solid var(--pico-muted-border-color);
  border-radius: var(--pico-border-radius);

  button {
    width: auto;
    margin: 0;
    padding: .2rem .6rem;
    border: 0;
    background: transparent;
    color: var(--pico-muted-color);
    font-size: .7rem;

    &.active { background: color-mix(in srgb, var(--pico-primary) 18%, transparent); color: var(--pico-primary); }
  }
}

.bulk { display: flex; gap: .75rem; }
.bulk button { width: auto; margin: 0; padding: 0; border: 0; background: transparent; color: var(--pico-muted-color); font-size: .65rem; }
.bulk button:hover { color: inherit; }

.species-modal__list { min-height: 0; margin-top: .7rem; overflow-y: auto; padding-right: .25rem; }

.genus + .genus { margin-top: .5rem; }

.genus-header,
.species-option {
  display: grid;
  align-items: center;
  gap: .45rem;
  width: 100%;
  margin: 0;
  border: 0;
  border-radius: 0;
  background: transparent;
  color: inherit;
  text-align: left;
}

.genus-header {
  grid-template-columns: 1rem auto 1fr;
  padding: .3rem .35rem;
  border-bottom: 1px solid var(--pico-muted-border-color);
  font-size: .76rem;

  small { color: var(--pico-muted-color); font-size: .65rem; }
}

.species-option {
  grid-template-columns: 1rem minmax(0, 1fr) 3.6rem 5.2rem;
  padding: .22rem .35rem;
  font-size: .72rem;

  &.nested { padding-left: 1.4rem; }
  &:hover { background: color-mix(in srgb, var(--pico-primary) 7%, transparent); }
  &.unchecked { opacity: .45; }
}

.mdi-checkbox-marked,
.mdi-minus-box { color: var(--pico-primary); }

.name { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
.value { font-weight: 700; font-variant-numeric: tabular-nums; text-align: right; }
.bonus { color: inherit; font-size: .66rem; font-variant-numeric: tabular-nums; text-align: right; }
.bonus strong { color: #f5c542; font-weight: 700; }

footer { justify-content: flex-end; padding-top: 1rem; }
footer button { width: 110px; margin: 0; padding: .5rem; font-size: .72rem; font-weight: 700; }

.custom-scrollbar::-webkit-scrollbar { width: 4px; }
.custom-scrollbar::-webkit-scrollbar-track { background: transparent; }
.custom-scrollbar::-webkit-scrollbar-thumb { background: var(--pico-muted-border-color); border-radius: 10px; }

.species-modal-enter-active, .species-modal-leave-active { transition: opacity .16s ease; }
.species-modal-enter-from, .species-modal-leave-to { opacity: 0; }
</style>
