<script setup lang="ts">
import ExobioStatisticsBlock from './components/ExobioStatisticsBlock.vue'
</script>

<template>
  <div class="statistics-page">
    <!-- Un bloc par sujet ; l'exobiologie est le premier. -->
    <ExobioStatisticsBlock />
  </div>
</template>

<style lang="scss" scoped>
.statistics-page {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
  width: 100%;
  max-width: 1300px;
  margin: 0 auto;
  padding: 1rem 1.5rem;
}
</style>
