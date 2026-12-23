<script setup lang="ts">
import { computed } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import ModuleTabs from '@/components/ui/ModuleTabs.vue'
import type { ModuleTab } from '@/components/ui/moduleTabs.types'
import { useItineraryStore } from '@/modules/EliteDangerous/itinerary/store/itinerary.store'

// Sous-menu du module : un onglet par route enfant, dans l'ordre des routes (Paramètres en dernier).
const route = useRoute()
const router = useRouter()
const itinerary = useItineraryStore()

const tabs = computed<ModuleTab[]>(() => {
  const parent = route.matched.find(r => r.name === 'elite_dangerous')
  return (parent?.children ?? []).map(child => ({
    key: child.name as string,
    label: child.meta?.label as string,
    icon: child.meta?.icon as string | undefined,
  }))
})

const active = computed(() => tabs.value.find(tab => route.matched.some(r => r.name === tab.key))?.key ?? '')

function goTo(name: string) {
  if (route.name !== name) router.push({ name })
  // Onglet déjà ouvert : retour à la liste des itinéraires.
  else if (name === 'elite_dangerous_itinerary') itinerary.closeItinerary()
}
</script>

<template>
  <ModuleTabs :tabs="tabs" :active="active" @select="goTo" />
</template>
