<script setup lang="ts">
import EliteJournalSection from './components/EliteJournalSection.vue'
import FleetCarrierSection from './components/FleetCarrierSection.vue'
</script>

<template>
  <div class="elite-settings">
    <EliteJournalSection />
    <FleetCarrierSection />
  </div>
</template>

<style lang="scss" scoped>
.elite-settings {
  display: flex;
  flex-direction: column;
  gap: 2rem;
  width: 100%;
  max-width: 1200px;
  margin: 0 auto;
  padding: 1rem 1.5rem;
}
</style>
