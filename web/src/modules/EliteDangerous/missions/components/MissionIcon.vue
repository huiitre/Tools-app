<script setup lang="ts">
import missionIcon from '../assets/mission.svg'

// Globe des missions du jeu, redessiné par EDAssets (licence : assets/mission.LICENSE), en bleu.
</script>

<template>
  <img class="mission-icon" :src="missionIcon" alt="">
</template>

<style lang="scss" scoped>
.mission-icon {
  flex: none;
  width: 1.15em;
  height: 1.15em;
}
</style>
