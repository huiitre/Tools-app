<script setup lang="ts">
import { onBeforeUnmount, ref, useId } from 'vue'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import { fetchSystemNames } from '../fetch/search.fetch'

// Nom d'un système, avec les noms connus proposés pendant la saisie. La saisie libre reste possible.
// Le bouton met le système où se trouve le commandant.
defineProps<{ placeholder: string }>()
const name = defineModel<string | null>({ required: true })

const navigation = useNavigationStore()

const MIN_LENGTH = 3
const TYPING_PAUSE_MS = 300

const listId = useId()
const suggestions = ref<string[]>([])
// Suggestion parcourue au clavier ; -1 : aucune.
const highlighted = ref(-1)
let timer: ReturnType<typeof setTimeout> | undefined
let request: AbortController | undefined

function close() {
  clearTimeout(timer)
  request?.abort()
  suggestions.value = []
  highlighted.value = -1
}

// Une demande par pause de saisie ; la précédente est abandonnée.
function onInput(event: Event) {
  const typed = (event.target as HTMLInputElement).value
  name.value = typed
  close()
  const start = typed.trim()
  if (start.length >= MIN_LENGTH) timer = setTimeout(() => void suggest(start), TYPING_PAUSE_MS)
}

async function suggest(start: string) {
  const current = new AbortController()
  request = current
  try {
    const { data } = await fetchSystemNames(start, current.signal)
    if (!current.signal.aborted) suggestions.value = data
  } catch {
    // Simple aide : sans réponse, le nom se tape en entier.
  }
}

function choose(suggestion: string) {
  name.value = suggestion
  close()
}

function onKeydown(event: KeyboardEvent) {
  const count = suggestions.value.length
  if (count === 0) return
  if (event.key === 'ArrowDown') highlighted.value = (highlighted.value + 1) % count
  else if (event.key === 'ArrowUp') highlighted.value = (highlighted.value <= 0 ? count : highlighted.value) - 1
  else if (event.key === 'Enter' && highlighted.value >= 0) choose(suggestions.value[highlighted.value])
  else if (event.key === 'Escape') close()
  else return
  event.preventDefault()
}

onBeforeUnmount(close)
</script>

<template>
  <span class="system-name">
    <input
      :value="name"
      type="text"
      maxlength="100"
      autocomplete="off"
      role="combobox"
      aria-autocomplete="list"
      :aria-expanded="suggestions.length > 0"
      :aria-controls="listId"
      :aria-activedescendant="highlighted >= 0 ? `${listId}-${highlighted}` : undefined"
      :placeholder="placeholder"
      @input="onInput"
      @keydown="onKeydown"
      @blur="close"
    >
    <button
      type="button"
      class="here"
      :disabled="!navigation.currentSystem"
      :title="navigation.currentSystem ? `Mettre mon système actuel : ${navigation.currentSystem.name}` : 'Position inconnue sans le jeu'"
      aria-label="Mettre mon système actuel"
      @click.prevent="navigation.currentSystem && choose(navigation.currentSystem.name)"
    ><i class="mdi mdi-navigation-variant" aria-hidden="true" /></button>
    <!-- mousedown sans effet par défaut : le champ garde le focus jusqu'au clic. -->
    <ul v-show="suggestions.length > 0" :id="listId" role="listbox" @mousedown.prevent>
      <li
        v-for="(suggestion, index) in suggestions"
        :id="`${listId}-${index}`"
        :key="suggestion"
        role="option"
        :aria-selected="index === highlighted"
        :class="{ highlighted: index === highlighted }"
        @click.prevent="choose(suggestion)"
      >
        {{ suggestion }}
      </li>
    </ul>
  </span>
</template>

<style lang="scss" scoped>
.system-name { position: relative; display: flex; gap: 0.3rem; margin-top: 0.25rem; }
input { flex: 1; min-width: 0; height: 2rem; margin: 0; padding: 0 0.6rem; font-size: 0.8rem; }

.here {
  flex: 0 0 auto;
  width: 2rem;
  height: 2rem;
  margin: 0;
  padding: 0;
  color: var(--pico-muted-color);
  font-size: 1rem;
  line-height: 1;
  background: none;
  border: 1px solid var(--pico-muted-border-color);
  box-shadow: none;

  &:hover:not(:disabled) { color: var(--pico-primary); }
}

ul {
  position: absolute;
  z-index: 10;
  top: calc(100% + 2px);
  left: 0;
  right: 0;
  max-height: 14rem;
  margin: 0;
  padding: 0.2rem 0;
  overflow-y: auto;
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-muted-border-color);
  border-radius: var(--pico-border-radius);
}

li {
  margin: 0;
  padding: 0.3rem 0.6rem;
  color: var(--pico-color);
  font-size: 0.8rem;
  list-style: none;
  cursor: pointer;

  &:hover, &.highlighted { color: var(--pico-primary); }
}
</style>
