<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref } from 'vue'
import type { ModuleTab } from './moduleTabs.types'
import { countVisibleTabs } from './moduleTabs.layout'
import type { ModuleTabsWidths } from './moduleTabs.layout'
import ModuleTabsMenu from './ModuleTabsMenu.vue'
import ModuleTodoButton from '@/modules/Todolist/components/ModuleTodoButton.vue'

// En-tête commun aux modules : choix propre au module, onglets, boutons du module, puis bouton To-do.
// Les derniers onglets passent dans un menu « Plus » quand la place manque.
const props = defineProps<{
  tabs: ModuleTab[]
  active: string
}>()

const emit = defineEmits<{ (e: 'select', key: string): void }>()

const bar = ref<HTMLElement | null>(null)
const ruler = ref<HTMLElement | null>(null)
const moreButton = ref<HTMLElement | null>(null)

const widths = ref<ModuleTabsWidths>({ tabs: [], more: 0, chevron: 0 })
const available = ref(Infinity)
const menuOpen = ref(false)

const activeIndex = computed(() => props.tabs.findIndex(tab => tab.key === props.active))
const visibleCount = computed(() => countVisibleTabs(widths.value, activeIndex.value, available.value))
const visibleTabs = computed(() => props.tabs.slice(0, visibleCount.value))
const hiddenTabs = computed(() => props.tabs.slice(visibleCount.value))
const hiddenActive = computed(() => hiddenTabs.value.find(tab => tab.key === props.active))

function measure() {
  if (!bar.value || !ruler.value) return

  const lefts = Array.from(ruler.value.children, child => child.getBoundingClientRect().left)
  widths.value = {
    tabs: lefts.slice(1).map((left, index) => left - lefts[index]!),
    more: ruler.value.lastElementChild!.getBoundingClientRect().width,
    chevron: ruler.value.querySelector('.chevron')!.getBoundingClientRect().width,
  }
  available.value = bar.value.getBoundingClientRect().width
}

const observer = new ResizeObserver(measure)

onMounted(() => {
  for (const element of [bar.value, ruler.value]) if (element) observer.observe(element)
})
onBeforeUnmount(() => observer.disconnect())

function selectHidden(key: string) {
  menuOpen.value = false
  emit('select', key)
}
</script>

<template>
  <div class="module-tabs">
    <div v-if="$slots.start" class="start"><slot name="start" /></div>
    <div ref="bar" class="tabs">
      <div class="visible" role="tablist">
        <button
          v-for="tab in visibleTabs"
          :key="tab.key"
          type="button"
          role="tab"
          class="tab"
          :disabled="tab.disabled"
          :aria-selected="active === tab.key"
          :class="{ active: active === tab.key }"
          @click="emit('select', tab.key)"
        >
          <i v-if="tab.icon" :class="['mdi', tab.icon]" aria-hidden="true" /> {{ tab.label }}
        </button>
      </div>
      <button
        v-if="hiddenTabs.length"
        ref="moreButton"
        type="button"
        class="tab more"
        :class="{ active: hiddenActive }"
        :aria-expanded="menuOpen"
        :aria-label="hiddenActive ? `${hiddenActive.label}, autres onglets` : 'Autres onglets'"
        @click="menuOpen = !menuOpen"
      >
        <i v-if="hiddenActive?.icon" :class="['mdi', hiddenActive.icon]" aria-hidden="true" /> {{ hiddenActive?.label ?? 'Plus' }}<i class="mdi mdi-chevron-down chevron" aria-hidden="true" />
      </button>
      <ModuleTabsMenu
        v-if="menuOpen && hiddenTabs.length"
        :tabs="hiddenTabs"
        :active="active"
        :opener="moreButton"
        @select="selectHidden"
        @close="menuOpen = false"
      />
    </div>
    <div class="end">
      <slot name="end" />
      <ModuleTodoButton />
    </div>

    <!-- Copie invisible de tous les onglets, pour connaître leur largeur même quand ils sont dans le menu. -->
    <div class="ruler-frame" aria-hidden="true">
      <div ref="ruler" class="ruler">
        <button v-for="tab in tabs" :key="tab.key" type="button" class="tab" tabindex="-1">
          <i v-if="tab.icon" :class="['mdi', tab.icon]" /> {{ tab.label }}
        </button>
        <button type="button" class="tab" tabindex="-1">Plus<i class="mdi mdi-chevron-down chevron" /></button>
      </div>
    </div>
  </div>
</template>

<style lang="scss" scoped>
.module-tabs {
  position: relative;
  display: flex;
  align-items: center;
  min-height: 2.6rem;
  border-bottom: 1px solid var(--pico-muted-border-color);
}

.start { flex: none; padding: 0 0.5rem 0 0.75rem; }

.end {
  display: flex;
  flex: none;
  align-items: center;
  margin-left: auto;
}

.tabs {
  display: flex;
  flex: 1 1 0;
  align-self: stretch;
  gap: 0.25rem;
  min-width: 0;
  margin-bottom: -1px;
}

.visible,
.ruler {
  display: flex;
  flex: none;
  gap: 0.25rem;

  &:empty { display: none; }
}

.ruler-frame {
  position: absolute;
  inset: 0 0 auto;
  height: 0;
  overflow: hidden;
  visibility: hidden;
}

.ruler { width: max-content; }

.tab {
  flex: none;
  margin: 0;
  width: auto;
  padding: 0.5rem 1rem;
  background: transparent;
  border: 0;
  border-bottom: 2px solid transparent;
  border-radius: 0;
  color: var(--pico-muted-color);
  font-size: 0.9rem;
  white-space: nowrap;

  &:hover { color: inherit; }
  &.active { color: var(--pico-primary); border-bottom-color: var(--pico-primary); }
}

// Très étroit : même seul, le bouton ne déborde pas sur la droite.
.more {
  flex: 0 1 auto;
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
}

.chevron {
  display: inline-block;
  width: 1.25em;
  text-align: right;
}

// Le choix propre au module passe sur sa propre ligne, au-dessus des onglets.
@media (max-width: 768px) {
  .module-tabs:has(.start) { flex-wrap: wrap; }
  .start { flex-basis: 100%; padding: 0.4rem 0.75rem; }
  .tabs { flex: 1 1 8rem; }
}
</style>
