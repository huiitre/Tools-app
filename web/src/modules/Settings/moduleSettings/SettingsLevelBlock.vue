<script setup lang="ts">
import type { SettingsLevel } from './moduleSettings.types'

defineProps<{ level: SettingsLevel }>()

const TITLES: Record<SettingsLevel, string | null> = {
  everyone: null,
  moderator: 'Réservé aux modérateurs',
  admin: 'Réservé aux administrateurs',
}
</script>

<template>
  <div class="level-block" :class="level">
    <p v-if="TITLES[level]" class="level-title">{{ TITLES[level] }}</p>
    <slot />
  </div>
</template>

<style lang="scss" scoped>
.level-block {
  display: flex;
  flex-direction: column;
  gap: 2rem;

  &.moderator { --level-color: #d97706; }
  &.admin { --level-color: var(--pico-del-color); }

  &.moderator, &.admin {
    gap: 1rem;
    padding: 1rem;
    border: 1px solid var(--level-color);
    border-radius: var(--pico-border-radius);
  }
}

.level-title {
  margin: 0;
  font-size: 0.8rem;
  font-weight: 600;
  color: var(--level-color);
}
</style>
