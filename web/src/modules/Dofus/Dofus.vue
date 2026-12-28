<script setup lang="ts">
import { onBeforeUnmount, onMounted, watch } from 'vue'

import ModuleLayout from '@/components/ui/ModuleLayout.vue'
import DofusNav from '@/modules/Dofus/shared/components/DofusNav.vue'
import toast from '@/services/toast'
import { useFetchGameVersions } from '@/modules/Dofus/game/fetch/game.fetch'
import { useFetchGameServers } from '@/modules/Dofus/game/fetch/game.fetch'
import { useDofusStore } from '@/modules/Dofus/dofus.store'
import { useDofusConfigStore } from '@/modules/Dofus/preferences/preferences.store'
import { useSnifferConfigStore } from '@/modules/Dofus/shared/snifferConfig.store'
import { useItemPrices } from '@/modules/Dofus/almanax/composables/useItemPrices'
import { useWorkshopStore } from '@/modules/Dofus/workshop/store/workshop.store'
import { errorMessage } from '@/services/errorMessage'

const { startAutoRefresh, stopAutoRefresh } = useItemPrices()

const dofusStore = useDofusStore()
const dofusConfig = useDofusConfigStore()
const snifferConfig = useSnifferConfigStore()

const loadGameServers = async () => {
  if (dofusStore.currentGameVersionId === null) return

  const { data: gameServers } = await useFetchGameServers()
  dofusStore.setGameServers(gameServers)

  if (
    dofusStore.currentGameServerId === null &&
    gameServers.length > 0
  ) {
    dofusStore.setCurrentGameServer(gameServers[0].id)
  }
}

const loadDofusModuleData = async () => {
  try {
    dofusStore.hydrateFromStorage()
    dofusConfig.hydrateFromStorage()

    const { data: gameVersions } = await useFetchGameVersions()
    dofusStore.setGameVersions(gameVersions)

    if (dofusStore.currentGameVersionId === null && gameVersions.length > 0) {
      dofusStore.setCurrentGameVersion(gameVersions[0].id)
    }

  } catch (e: any) {
    console.error('Dofus.vue | loadDofusModuleData', e)
    toast.error(errorMessage(e, 'Erreur lors du chargement des données du module Dofus'))
  }
}

watch(
  () => dofusStore.currentGameVersionId,
  async () => {
    if (dofusStore.currentGameVersionId === null) return

    dofusStore.setGameServers([])
    await loadGameServers()

    const workshopStore = useWorkshopStore()
    await Promise.all([
      workshopStore.fetchTags(),
      workshopStore.fetchBreeds(),
      workshopStore.fetchJobs(),
      workshopStore.fetchWorkshops()
    ])
  },
  { immediate: true }
)

onMounted(() => {
  loadDofusModuleData()
  snifferConfig.hydrate()
  startAutoRefresh() 
})

onBeforeUnmount(() => {
  stopAutoRefresh()
})

</script>

<template>
  <ModuleLayout>
    <template #header><DofusNav /></template>
  </ModuleLayout>
</template>
