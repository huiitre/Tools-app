<script setup lang="ts">
import { onMounted } from 'vue'
import ModuleLayout from '@/components/ui/ModuleLayout.vue'
import RiotNav from '@/modules/Riot/shared/components/RiotNav.vue'
import ValorantLinkAccountModal from '@/modules/Riot/valorant/components/ValorantLinkAccountModal.vue'
import { useValorantAccounts } from '@/modules/Riot/valorant/composables/useValorantAccounts'

const { ensureLoaded } = useValorantAccounts()

onMounted(() => {
  ensureLoaded()
})
</script>

<template>
  <div class="riot">
    <ModuleLayout>
      <template #header><RiotNav /></template>
    </ModuleLayout>
    <ValorantLinkAccountModal />
  </div>
</template>

<style lang="scss" scoped>
.riot { height: 100%; }
</style>
