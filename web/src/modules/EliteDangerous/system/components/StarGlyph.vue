<script setup lang="ts">
import { computed } from 'vue'
import { isScoopable } from '@/modules/EliteDangerous/navigation/utils/nextJump'
import { starLetter, starTone } from '../utils/starLook'

// Étoile dessinée à sa couleur, éclairée en haut à gauche, avec la lettre de sa classe.
const props = defineProps<{
  starClass: string
  size: number
}>()

const tone = computed(() => starTone(props.starClass))
const title = computed(() => `Classe ${props.starClass}${isScoopable(props.starClass) ? ' · écopable' : ''}`)
</script>

<template>
  <span class="star" :class="tone" :style="{ '--size': `${size}px` }" :title="title">{{ starLetter(starClass) }}</span>
</template>

<style lang="scss" scoped>
.star {
  // Éclairé, milieu, bord, lettre.
  --lit: #fff6cd;
  --mid: #ffb45a;
  --rim: #d9731c;
  --ink: #2a1400;

  display: inline-flex;
  flex-shrink: 0;
  align-items: center;
  justify-content: center;
  width: var(--size);
  height: var(--size);
  border-radius: 50%;
  background: radial-gradient(circle at 34% 30%, var(--lit) 0%, var(--mid) 45%, var(--rim) 100%);
  box-shadow: 0 0 calc(var(--size) * 0.35) color-mix(in srgb, var(--mid) 45%, transparent);
  color: var(--ink);
  font-size: calc(var(--size) * 0.45);
  font-weight: 700;
  line-height: 1;

  &.blue { --lit: #e1ecff; --mid: #96b9ff; --rim: #466edc; --ink: #081230; }
  &.white { --lit: #fff; --mid: #dee6ff; --rim: #a0afe1; --ink: #12182c; }
  &.yellow-white { --lit: #fffceb; --mid: #fff0c8; --rim: #dec88c; --ink: #2c220a; }
  &.yellow { --lit: #fff6cd; --mid: #ffdc78; --rim: #daa52d; --ink: #2c1c00; }
  &.red { --lit: #ffcdaf; --mid: #ff8058; --rim: #c44226; --ink: #2c0a00; }
  &.brown { --lit: #e8b092; --mid: #a86650; --rim: #683a30; --ink: #ffeee4; }
  &.neutron { --lit: #e1fcff; --mid: #78dcff; --rim: #2492da; --ink: #00182c; }
  &.dwarf { --lit: #f8fbff; --mid: #cedcff; --rim: #92a6dc; --ink: #0e1428; }
  &.black { --lit: #605c78; --mid: #2c2a3a; --rim: #0e0e16; --ink: #f0f0f5; }
}
</style>
