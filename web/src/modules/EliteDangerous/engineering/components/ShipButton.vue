<script setup lang="ts">
// Entrée d'une liste de vaisseaux : son nom, et une précision en dessous. copied : projet copié d'un vaisseau possédé.
defineProps<{ label: string; detail: string; active: boolean; copied?: boolean }>()
</script>

<template>
  <button type="button" class="ship" :class="{ active }" :aria-current="active">
    <span><i v-if="copied" class="mdi mdi-rocket-launch" title="Copie d'un de tes vaisseaux" role="img" aria-label="Copie d'un de tes vaisseaux" /> {{ label }}</span>
    <small>{{ detail }}</small>
  </button>
</template>

<style lang="scss" scoped>
.ship {
  display: flex;
  flex-direction: column;
  width: 100%;
  margin: 0;
  padding: 0.35rem 0.6rem;
  color: inherit;
  font-size: 0.83rem;
  font-weight: 400;
  line-height: 1.3;
  text-align: left;
  background: none;
  border: none;
  border-radius: var(--pico-border-radius);
  box-shadow: none;

  .mdi { color: var(--pico-primary); font-size: 0.8rem; }
  small { color: var(--pico-muted-color); font-size: 0.72rem; }
  &:hover { background: color-mix(in srgb, var(--pico-muted-color) 14%, transparent); }
  &.active { font-weight: 600; background: color-mix(in srgb, var(--pico-primary) 16%, transparent); }
}
</style>
