<script setup lang="ts">
import ModuleSettings from '@/modules/Settings/moduleSettings/ModuleSettings.vue'
import EliteJournalSection from './components/EliteJournalSection.vue'
</script>

<template>
  <ModuleSettings module-code="elite_dangerous">
    <template #everyone><EliteJournalSection /></template>
  </ModuleSettings>
</template>
