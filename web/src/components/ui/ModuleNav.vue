<script setup lang="ts">
import { computed } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import ModuleTabs from './ModuleTabs.vue'
import type { ModuleTab } from './moduleTabs.types'

// En-tête d'un module à plusieurs pages : un onglet par route enfant, dans l'ordre des routes.
const props = defineProps<{ disabledTabs?: string[] }>()

// Clic sur l'onglet déjà ouvert.
const emit = defineEmits<{ (e: 'reselect', name: string): void }>()

const route = useRoute()
const router = useRouter()

// Figé : pendant la transition vers une autre page, l'adresse désigne déjà le module suivant.
const pages = route.matched[0]?.children ?? []

const tabs = computed<ModuleTab[]>(() => pages.map(page => ({
  key: page.name as string,
  label: page.meta?.label as string,
  icon: page.meta?.icon as string | undefined,
  disabled: props.disabledTabs?.includes(page.name as string),
})))

const active = computed(() => tabs.value.find(tab => route.matched.some(match => match.name === tab.key))?.key ?? '')

function goTo(name: string) {
  if (route.name === name) emit('reselect', name)
  else router.push({ name })
}
</script>

<template>
  <ModuleTabs :tabs="tabs" :active="active" @select="goTo">
    <template v-if="$slots.start" #start><slot name="start" /></template>
    <template v-if="$slots.end" #end><slot name="end" /></template>
  </ModuleTabs>
</template>
