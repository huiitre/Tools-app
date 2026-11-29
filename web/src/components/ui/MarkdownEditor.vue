<script setup lang="ts">
import { nextTick, ref } from 'vue'
import {
  apply,
  continueList,
  insertLink,
  toggleLinePrefix,
  toggleWrap,
  type LineKind,
  type Replacement,
} from '@/utils/markdown/markdownEditing'

const model = defineModel<string>({ required: true })

defineProps<{
  placeholder?: string
}>()

const emit = defineEmits<{
  blur: [event: FocusEvent]
  cancel: []
  submit: []
}>()

const textarea = ref<HTMLTextAreaElement | null>(null)

defineExpose({ focus: () => textarea.value?.focus() })

// insertText garde l'historique d'annulation du champ (Ctrl+Z) ; repli si le navigateur le refuse.
async function replace(replacement: Replacement) {
  const field = textarea.value
  if (!field) return
  field.focus()
  field.setSelectionRange(replacement.start, replacement.end)
  const inserted = replacement.insert
    ? document.execCommand('insertText', false, replacement.insert)
    : document.execCommand('delete')
  if (!inserted) model.value = apply(model.value, replacement)
  await nextTick()
  field.setSelectionRange(replacement.selectionStart, replacement.selectionEnd)
}

function selection() {
  const field = textarea.value!
  return { text: model.value, start: field.selectionStart, end: field.selectionEnd }
}

function wrap(marker: string, placeholder: string) {
  const { text, start, end } = selection()
  replace(toggleWrap(text, start, end, marker, placeholder))
}

function link() {
  const { text, start, end } = selection()
  replace(insertLink(text, start, end))
}

function prefix(kind: LineKind) {
  const { text, start, end } = selection()
  replace(toggleLinePrefix(text, start, end, kind))
}

function onKeydown(event: KeyboardEvent) {
  if (event.key === 'Escape') return emit('cancel')
  if (event.key === 'Enter' && (event.ctrlKey || event.metaKey)) return emit('submit')

  if (event.key === 'Enter' && !event.shiftKey) {
    const { text, start, end } = selection()
    const next = start === end ? continueList(text, start) : null
    if (next) {
      event.preventDefault()
      replace(next)
    }
    return
  }

  if (!(event.ctrlKey || event.metaKey)) return
  const shortcuts: Record<string, () => void> = {
    b: () => wrap('**', 'gras'),
    i: () => wrap('*', 'italique'),
    k: link,
  }
  const action = shortcuts[event.key.toLowerCase()]
  if (action) {
    event.preventDefault()
    action()
  }
}

// mousedown.prevent sur la barre : un clic sur un bouton ne doit pas retirer le focus du champ,
// sinon la description serait enregistrée et l'éditeur refermé avant l'action.
const tools: { icon: string; title: string; run: () => void }[] = [
  { icon: 'mdi-format-bold', title: 'Gras (Ctrl+B)', run: () => wrap('**', 'gras') },
  { icon: 'mdi-format-italic', title: 'Italique (Ctrl+I)', run: () => wrap('*', 'italique') },
  { icon: 'mdi-format-strikethrough-variant', title: 'Barré', run: () => wrap('~~', 'barré') },
  { icon: 'mdi-code-tags', title: 'Code', run: () => wrap('`', 'code') },
  { icon: 'mdi-link-variant', title: 'Lien (Ctrl+K)', run: link },
  { icon: 'mdi-format-list-bulleted', title: 'Liste à puces', run: () => prefix('bullet') },
  { icon: 'mdi-format-list-numbered', title: 'Liste numérotée', run: () => prefix('number') },
  { icon: 'mdi-format-list-checkbox', title: 'Cases à cocher', run: () => prefix('task') },
]
</script>

<template>
  <div class="markdown-editor">
    <div class="toolbar" @mousedown.prevent>
      <button
        v-for="tool in tools"
        :key="tool.icon"
        type="button"
        class="tool"
        :title="tool.title"
        @click="tool.run"
      >
        <i class="mdi" :class="tool.icon" />
      </button>
    </div>
    <textarea
      ref="textarea"
      v-model="model"
      rows="7"
      :placeholder="placeholder"
      @keydown="onKeydown"
      @blur="emit('blur', $event)"
    />
  </div>
</template>

<style lang="scss" scoped>
.markdown-editor {
  display: flex;
  flex-direction: column;
  border: 1px solid var(--pico-form-element-border-color);
  border-radius: var(--pico-border-radius);
  background: var(--pico-form-element-background-color);

  &:focus-within { border-color: var(--pico-primary-border); }
}

.toolbar {
  display: flex;
  flex-wrap: wrap;
  gap: 0.1rem;
  padding: 0.2rem 0.3rem;
  border-bottom: 1px solid var(--pico-muted-border-color);
}

.tool {
  margin: 0;
  width: 1.8rem;
  height: 1.8rem;
  padding: 0;
  border: none;
  border-radius: 6px;
  background: transparent;
  color: var(--pico-muted-color);
  display: inline-flex;
  align-items: center;
  justify-content: center;
  font-size: 1.05rem;
  cursor: pointer;

  &:hover { background: color-mix(in srgb, var(--pico-muted-border-color) 45%, transparent); color: inherit; }
}

textarea {
  margin: 0;
  border: none;
  border-radius: 0 0 var(--pico-border-radius) var(--pico-border-radius);
  background: transparent;
  box-shadow: none !important;
  font-size: 0.8rem;
  padding: 0.5rem 0.6rem;
  resize: vertical;
  min-height: 9rem;
}
</style>
