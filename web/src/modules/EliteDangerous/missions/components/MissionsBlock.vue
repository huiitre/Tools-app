<script setup lang="ts">
import { computed } from 'vue'
import { isOverlaySupported } from '@/modules/Core/Overlay/services/overlay.service'
import { copyText } from '@/modules/EliteDangerous/itinerary/utils/itineraryClipboard'
import CollapsibleCard from '@/modules/EliteDangerous/shared/components/CollapsibleCard.vue'
import { formatCredits } from '@/modules/EliteDangerous/shared/utils/formatCredits'
import { toggleMissionsOverlay } from '../overlay/missionsOverlay.bridge'
import { useMissionFilterStore } from '../store/missionFilter.store'
import { useMissionsStore } from '../store/missions.store'
import MissionIcon from './MissionIcon.vue'
import MissionLines from './MissionLines.vue'

// Bloc du tableau de bord : toutes les missions en cours, et celles que l'overlay montre.
const missions = useMissionsStore()
const filter = useMissionFilterStore()
const overlaySupported = isOverlaySupported()
const nothingToShow = computed(() => filter.overlayMissions.length === 0)
const overlayOpen = computed(() => filter.overlayShown && !nothingToShow.value)
</script>

<template>
  <CollapsibleCard v-if="missions.missions.length > 0" :title="`Missions en cours (${missions.missions.length})`" storage-key="elite.dashboard.missions">
    <template #icon><MissionIcon /></template>
    <template #actions>
      <button
        v-if="overlaySupported"
        type="button"
        class="overlay-button"
        :class="{ outline: !overlayOpen }"
        :disabled="nothingToShow"
        :title="nothingToShow ? 'Coche au moins une mission' : undefined"
        @click="toggleMissionsOverlay"
      >
        <i class="mdi mdi-picture-in-picture-top-right" aria-hidden="true" />
        {{ overlayOpen ? "Fermer l'overlay" : 'Overlay' }}
      </button>
    </template>
    <MissionLines class="lines" :missions="missions.missions" @copy="copyText">
      <template #before="{ mission }">
        <input
          type="checkbox"
          :checked="filter.isShown(mission.id)"
          :aria-label="`Afficher dans l'overlay : ${mission.title}`"
          @change="filter.toggle(mission.id)"
        >
      </template>
      <template #details="{ mission }">
        <span v-if="mission.destination && mission.faction" class="detail">{{ mission.faction }}</span>
        <span v-if="mission.reward" class="reward">{{ formatCredits(mission.reward) }} cr</span>
      </template>
    </MissionLines>
  </CollapsibleCard>
</template>

<style lang="scss" scoped>
.overlay-button {
  flex: none;
  width: auto;
  margin: 0;
  padding: 0.3rem 0.75rem;
  font-size: 0.8rem;
}

.lines {
  font-size: 0.85rem;

  :deep(li) { padding: 0.4rem 0; border-bottom: 1px solid var(--pico-muted-border-color); }
  :deep(li:last-child) { padding-bottom: 0; border-bottom: none; }

  input { flex: none; margin: 0; }
}

.detail { overflow: hidden; color: var(--pico-muted-color); text-overflow: ellipsis; }
.reward { flex: none; color: #f5c542; }
</style>
