<script setup lang="ts">
import type { EngineerWork } from '../utils/engineerWorks'

// Ce qu'un ingénieur améliore : un module et son grade maximum (à pied, ses modifications), ses plans une fois déplié.
defineProps<{ works: EngineerWork[]; open: boolean }>()
</script>

<template>
  <small v-if="works.length === 0">Améliorations absentes des données</small>
  <ul v-else-if="open" class="details">
    <li v-for="work in works" :key="work.label">
      <span>{{ work.label }}</span>
      <span class="plans">
        <span v-for="plan in work.plans" :key="plan.name" :title="plan.name">{{ plan.label }}<b v-if="plan.topGrade" class="grade" :class="`g${plan.topGrade}`"> G{{ plan.topGrade }}</b></span>
      </span>
      <span v-if="work.experimentals.length > 0" class="plans">
        <span v-for="experimental in work.experimentals" :key="experimental.name" class="experimental" :title="experimental.name">{{ experimental.label }}</span>
      </span>
    </li>
  </ul>
  <span v-else class="works">
    <template v-for="work in works" :key="work.label">
      <span v-if="work.topGrade">{{ work.label }}<b class="grade" :class="`g${work.topGrade}`"> G{{ work.topGrade }}</b></span>
      <span v-else>{{ work.label }} : {{ work.plans.map(plan => plan.label).join(', ') }}</span>
    </template>
  </span>
</template>

<style lang="scss" scoped>
@use './engineering.scss';

small { color: var(--pico-muted-color); font-size: 0.75rem; }
.works, .plans { display: flex; flex-wrap: wrap; gap: 0 0.9rem; }
.details { display: grid; gap: 0.4rem; margin: 0.2rem 0 0; padding: 0; }
.details li { margin: 0; list-style: none; }
.plans { color: var(--pico-muted-color); font-size: 0.75rem; }
</style>
