<script setup lang="ts">
import { computed } from 'vue'
import { renderMarkdown } from '@/utils/markdown/renderMarkdown'
import { toggleTask } from '@/utils/markdown/markdownEditing'

// Affiche un texte Markdown nettoyé. Les liens s'ouvrent, les cases se cochent : `toggle-task`
// rend le texte source modifié, au parent de l'enregistrer. Un clic ailleurs remonte tel quel ;
// lien et case l'arrêtent (stopImmediatePropagation : le @click du parent est sur le même élément).
const props = defineProps<{
  source: string
}>()

const emit = defineEmits<{
  'toggle-task': [source: string]
}>()

const html = computed(() => renderMarkdown(props.source))

function onClick(event: MouseEvent) {
  const target = event.target as HTMLElement

  if (target.closest('a')) {
    event.stopImmediatePropagation()
    return
  }

  if (target instanceof HTMLInputElement && target.type === 'checkbox') {
    event.preventDefault()
    event.stopImmediatePropagation()
    emit('toggle-task', toggleTask(props.source, Number(target.dataset.taskIndex)))
  }
}
</script>

<template>
  <!-- Rendu nettoyé par DOMPurify (renderMarkdown) avant d'arriver ici. -->
  <div class="markdown-content" @click="onClick" v-html="html" />
</template>

<style lang="scss" scoped>
.markdown-content {
  overflow-wrap: anywhere;
}

// Contenu injecté par v-html : hors de portée des styles scoped, d'où :deep.
.markdown-content :deep() {
  p, ul, ol, pre, blockquote { margin: 0 0 0.35rem; }
  > :last-child { margin-bottom: 0; }
  ul, ol { padding-left: 1.2rem; }
  li { margin: 0.05rem 0; list-style: inherit; }
  ul { list-style: disc; }
  ol { list-style: decimal; }
  a { color: var(--pico-primary); text-decoration: underline; }

  // Le reset global (reset.scss) retire la graisse de strong/em et le trait de <del> ;
  // Pico colore <del> en rouge. Un barré reste barré, dans la couleur du texte.
  strong { color: var(--pico-color); font-weight: 700; }
  em { font-style: italic; }
  del, s { color: inherit; text-decoration: line-through; }

  code {
    font-size: 0.9em;
    padding: 0.05rem 0.3rem;
    border-radius: 4px;
    background: color-mix(in srgb, var(--pico-muted-border-color) 45%, transparent);
  }
  pre { padding: 0.5rem; border-radius: 6px; overflow-x: auto; }
  pre code { padding: 0; background: none; }
  blockquote { padding-left: 0.6rem; border-left: 3px solid var(--pico-muted-border-color); }
  h1, h2, h3, h4 { font-size: 1.05em; margin: 0.4rem 0 0.2rem; color: var(--pico-color); }

  // Cases à cocher GFM : pas de puce, case carrée cochable.
  li:has(> input[type='checkbox']) { list-style: none; margin-left: -1.2rem; }
  input[type='checkbox'] {
    width: 0.85rem;
    height: 0.85rem;
    margin: 0 0.35rem 0 0;
    vertical-align: -0.1rem;
    border-radius: 3px;
    cursor: pointer;
  }
}
</style>
