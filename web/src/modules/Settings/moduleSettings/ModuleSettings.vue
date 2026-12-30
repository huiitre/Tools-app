<script setup lang="ts">
import { computed, onMounted, ref, useSlots } from 'vue'
import toast from '@/services/toast'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { RoleCode } from '@/modules/Auth/types/auth.types'
import SettingsLevelBlock from './SettingsLevelBlock.vue'
import SettingsSectionForm from './SettingsSectionForm.vue'
import { fetchModuleSettings } from './moduleSettings.fetch'
import { sectionsOf } from './moduleSettings.utils'
import type { ModuleSetting, SettingsLevel } from './moduleSettings.types'

// Onglet Paramètres d'un module : ceux de l'API, plus ceux de la page (réglage local, bouton) dans le slot du bloc voulu.
const props = defineProps<{ moduleCode: string }>()
defineSlots<{ everyone?: () => unknown; moderator?: () => unknown; admin?: () => unknown }>()

const LEVELS: { level: SettingsLevel; role: RoleCode }[] = [
  { level: 'everyone', role: RoleCode.READ_ONLY },
  { level: 'moderator', role: RoleCode.MODERATOR },
  { level: 'admin', role: RoleCode.ADMIN },
]

const auth = useAuthStore()
const slots = useSlots()
const settings = ref<ModuleSetting[]>([])

const blocks = computed(() => LEVELS
  .filter(({ role }) => auth.hasModuleAccess(props.moduleCode, role))
  .map(({ level }) => ({ level, sections: sectionsOf(settings.value, level) }))
  .filter(({ level, sections }) => sections.length > 0 || slots[level]))

onMounted(async () => {
  try {
    settings.value = (await fetchModuleSettings(props.moduleCode)).data
  } catch {
    toast.error('Erreur lors du chargement des paramètres')
  }
})
</script>

<template>
  <div class="module-settings">
    <SettingsLevelBlock v-for="block in blocks" :key="block.level" :level="block.level">
      <slot :name="block.level" />
      <SettingsSectionForm v-for="section in block.sections" :key="section.title" :module-code="moduleCode" :section="section" />
    </SettingsLevelBlock>
  </div>
</template>

<style lang="scss" scoped>
.module-settings {
  display: flex;
  flex-direction: column;
  gap: 2rem;
}
</style>
