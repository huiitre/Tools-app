<script setup lang="ts">
import { computed } from 'vue'
import ModuleNav from '@/components/ui/ModuleNav.vue'
import DofusGameSelect from './DofusGameSelect.vue'
import DofusConfigButton from './DofusConfigButton.vue'
import ProxyConfigButton from './ProxyConfigButton.vue'
import CaptureConfigButton from '@/modules/Dofus/capture/components/CaptureConfigButton.vue'
import DofusSwitcherButton from '@/modules/Dofus/switcher/components/DofusSwitcherButton.vue'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { RoleCode } from '@/modules/Auth/types/auth.types'

const authStore = useAuthStore()

const disabledTabs = computed(() => authStore.hasModuleAccess('DOFUS', RoleCode.USER) ? [] : ['dofus-workshop'])
</script>

<template>
  <ModuleNav :disabled-tabs="disabledTabs">
    <template #start><DofusGameSelect /></template>
    <template #end>
      <DofusConfigButton />
      <ProxyConfigButton />
      <CaptureConfigButton />
      <DofusSwitcherButton />
    </template>
  </ModuleNav>
</template>
