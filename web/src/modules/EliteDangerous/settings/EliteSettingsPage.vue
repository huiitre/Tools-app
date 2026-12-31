<script setup lang="ts">
import ModuleSettings from '@/modules/Settings/moduleSettings/ModuleSettings.vue'
import EliteJournalSection from './components/EliteJournalSection.vue'
import EliteSyncSection from './components/EliteSyncSection.vue'
import SpanshImportSection from '@/modules/EliteDangerous/spanshImport/components/SpanshImportSection.vue'
</script>

<template>
  <ModuleSettings module-code="elite_dangerous">
    <template #everyone>
      <EliteJournalSection />
      <EliteSyncSection />
    </template>
    <template #admin><SpanshImportSection /></template>
  </ModuleSettings>
</template>
